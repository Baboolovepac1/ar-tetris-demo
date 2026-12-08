using System;
using UnityEngine;

// Inference for the exported 20 -> 24 -> 12 -> 1 MLP. Features match ml/train_risk.py.
public sealed class BoardRiskModel
{
    [Serializable]
    private class Layer
    {
        public float[] weights;
        public float[] biases;
    }

    [Serializable]
    private class ModelData
    {
        public Layer[] layers;
    }

    private readonly Layer[] layers;
    private readonly float[] features = new float[20];
    private readonly float[] hidden1 = new float[24];
    private readonly float[] hidden2 = new float[12];
    private readonly float[] output = new float[1];

    private BoardRiskModel(Layer[] layers) => this.layers = layers;

    public static BoardRiskModel Load()
    {
        TextAsset asset = Resources.Load<TextAsset>("BoardRiskModel");
        if (asset == null)
            return null;
        ModelData data = JsonUtility.FromJson<ModelData>(asset.text);
        Layer[] layers = data?.layers;
        if (layers?.Length != 3 || !Valid(layers[0], 20, 24) ||
            !Valid(layers[1], 24, 12) || !Valid(layers[2], 12, 1))
        {
            Debug.LogWarning("Board risk model has unexpected layer sizes.");
            return null;
        }
        return new BoardRiskModel(layers);
    }

    public float Predict(Column[] columns)
    {
        for (int x = 0; x < 10; x++)
        {
            int height = 0;
            int occupied = 0;
            for (int y = 0; y < 20; y++)
            {
                if (columns[x].row[y] == null)
                    continue;
                height = y + 1;
                occupied++;
            }
            features[x] = height / 20f;
            features[x + 10] = (height - occupied) / 20f;
        }

        Dense(layers[0], features, hidden1, true);
        Dense(layers[1], hidden1, hidden2, true);
        Dense(layers[2], hidden2, output, false);
        return 1f / (1f + Mathf.Exp(-output[0]));
    }

    private static bool Valid(Layer layer, int input, int output) =>
        layer?.weights?.Length == input * output && layer.biases?.Length == output;

    private static void Dense(Layer layer, float[] input, float[] output, bool relu)
    {
        for (int j = 0; j < output.Length; j++)
        {
            float sum = layer.biases[j];
            int start = j * input.Length;
            for (int i = 0; i < input.Length; i++)
                sum += layer.weights[start + i] * input[i];
            output[j] = relu ? Mathf.Max(0f, sum) : sum;
        }
    }
}
