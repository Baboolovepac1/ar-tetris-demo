"""Train a small neural network on simulated Tetris runs. Requires NumPy."""

import json
from pathlib import Path
from random import Random

import numpy as np


TETROMINOES = [
    [(0, 0), (1, 0), (2, 0), (3, 0)],
    [(0, 0), (1, 0), (0, 1), (1, 1)],
    [(0, 0), (1, 0), (2, 0), (1, 1)],
    [(0, 0), (1, 0), (2, 0), (0, 1)],
    [(0, 0), (1, 0), (2, 0), (2, 1)],
    [(0, 0), (1, 0), (1, 1), (2, 1)],
    [(1, 0), (2, 0), (0, 1), (1, 1)],
]
FULL_ROW = (1 << 10) - 1
HORIZON = 5


def rotations(shape):
    options = set()
    for _ in range(4):
        min_x, min_y = min(x for x, _ in shape), min(y for _, y in shape)
        options.add(tuple(sorted((x - min_x, y - min_y) for x, y in shape)))
        shape = [(y, -x) for x, y in shape]
    return sorted(options)


def placements(board, shapes):
    rows = len(board)
    for shape in shapes:
        width = max(x for x, _ in shape) + 1
        height = max(y for _, y in shape) + 1
        for left in range(11 - width):
            y = rows
            cells = [(1 << (left + dx), dy) for dx, dy in shape]
            while y and all(y + dy - 1 >= rows or not (board[y + dy - 1] & bit) for bit, dy in cells):
                y -= 1
            if y + height > 20:
                continue
            placed = board + [0] * max(0, y + height - rows)
            for bit, dy in cells:
                placed[y + dy] |= bit
            yield [row for row in placed if row != FULL_ROW]


def features(board):
    columns = [sum(((row >> x) & 1) << y for y, row in enumerate(board)) for x in range(10)]
    heights = [col.bit_length() for col in columns]
    holes = [height - col.bit_count() for height, col in zip(heights, columns)]
    return np.array([*heights, *holes], dtype=np.float32) / 20


def samples(seed, games):
    rng = Random(seed)
    shapes = list(map(rotations, TETROMINOES))
    data = []
    for _ in range(games):
        board, history, bag = [], [], []
        skill = rng.uniform(0, 0.65)
        for _ in range(50):
            history.append(features(board))
            if not bag:
                bag = shapes.copy()
                rng.shuffle(bag)
            moves = list(placements(board, bag.pop()))
            if not moves:
                data.extend((state, len(history) - i <= HORIZON) for i, state in enumerate(history))
                break
            if rng.random() < skill:
                board = min(rng.sample(moves, min(5, len(moves))), key=len)
            else:
                board = rng.choice(moves)
        else:
            data.extend((state, False) for state in history[:-HORIZON])
    return np.stack([x for x, _ in data]), np.array([[y] for _, y in data], dtype=np.float32)


def sigmoid(x):
    return 1 / (1 + np.exp(-np.clip(x, -35, 35)))


def forward(x, weights, biases):
    h1 = np.maximum(0, x @ weights[0] + biases[0])
    h2 = np.maximum(0, h1 @ weights[1] + biases[1])
    return h1, h2, sigmoid(h2 @ weights[2] + biases[2])


def main():
    x, y = samples(29, 1300)
    test_x, test_y = samples(104, 300)
    rng = np.random.default_rng(104)
    dims = [20, 24, 12, 1]
    weights = [rng.normal(0, (2 / incoming)**0.5, (incoming, outgoing)).astype(np.float32)
               for incoming, outgoing in zip(dims[:-1], dims[1:])]
    biases = [np.zeros(size, dtype=np.float32) for size in dims[1:]]
    for epoch in range(85):
        for ids in np.array_split(rng.permutation(len(x)), max(1, len(x) // 128)):
            inputs, labels = x[ids], y[ids]
            h1, h2, prediction = forward(inputs, weights, biases)
            d3 = (prediction - labels) / len(ids)
            d2 = (d3 @ weights[2].T) * (h2 > 0)
            d1 = (d2 @ weights[1].T) * (h1 > 0)
            for i, (activation, delta) in enumerate(zip((inputs, h1, h2), (d1, d2, d3))):
                rate = 0.12 if epoch < 50 else 0.05
                weights[i] -= rate * (activation.T @ delta)
                biases[i] -= rate * delta.sum(axis=0)

    _, _, scores = forward(test_x, weights, biases)
    predicted = scores >= 0.5
    accuracy = (predicted == test_y).mean()
    positive = test_y > 0
    recall = predicted[positive].mean()
    specificity = (~predicted[~positive]).mean()
    metrics = {
        "training_boards": len(x), "test_boards": len(test_x),
        "synthetic_accuracy": round(float(accuracy), 4),
        "synthetic_recall": round(float(recall), 4),
        "synthetic_specificity": round(float(specificity), 4),
    }
    model = {"layers": [
        {"weights": weights[i].T.flatten().tolist(), "biases": biases[i].tolist()}
        for i in range(3)
    ], "metrics": metrics}
    project = Path(__file__).resolve().parent.parent
    target = project / "Assets" / "Tetris Template" / "Resources" / "BoardRiskModel.json"
    target.write_text(json.dumps(model, separators=(",", ":")) + "\n", encoding="utf-8")
    print(json.dumps(metrics))


if __name__ == "__main__":
    main()
