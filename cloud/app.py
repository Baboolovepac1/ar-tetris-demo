import os
from contextlib import asynccontextmanager
from typing import Annotated, Literal

import psycopg
from fastapi import FastAPI, HTTPException, Query
from psycopg.rows import dict_row
from pydantic import BaseModel, Field


Board = Literal["2d-easy", "2d-normal", "2d-hard", "ar-easy", "ar-normal", "ar-hard"]


def connect():
    return psycopg.connect(os.environ["DATABASE_URL"], connect_timeout=5, row_factory=dict_row)


@asynccontextmanager
async def lifespan(_app):
    with connect() as db:
        db.execute("""
            CREATE TABLE IF NOT EXISTS leaderboard (
                board text NOT NULL,
                player_id varchar(32) NOT NULL,
                score integer NOT NULL CHECK (score BETWEEN 0 AND 10000000),
                updated_at timestamptz NOT NULL DEFAULT now(),
                PRIMARY KEY (board, player_id)
            )
        """)
        db.execute("""
            CREATE INDEX IF NOT EXISTS leaderboard_rank
            ON leaderboard (board, score DESC, updated_at, player_id)
        """)
    yield


app = FastAPI(title="AR Tetris Leaderboard", version="1.0", lifespan=lifespan)


class ScoreSubmission(BaseModel):
    board: Board
    player_id: Annotated[str, Field(pattern=r"^[a-f0-9]{32}$")]
    score: Annotated[int, Field(strict=True, ge=0, le=10_000_000)]


class ScoreReceipt(BaseModel):
    best_score: int


class Entry(BaseModel):
    name: str
    score: int


class Leaderboard(BaseModel):
    entries: list[Entry]


@app.get("/health")
def health():
    try:
        with connect() as db:
            db.execute("SELECT 1 FROM leaderboard LIMIT 1")
    except psycopg.Error as error:
        raise HTTPException(503, "Database unavailable") from error
    return {"status": "ok"}


@app.post("/v1/scores")
def submit_score(run: ScoreSubmission) -> ScoreReceipt:
    with connect() as db:
        db.execute("""
            INSERT INTO leaderboard (board, player_id, score)
            VALUES (%s, %s, %s)
            ON CONFLICT (board, player_id) DO UPDATE
            SET score = EXCLUDED.score, updated_at = now()
            WHERE EXCLUDED.score > leaderboard.score
        """, (run.board, run.player_id, run.score))
        best = db.execute("""
            SELECT score FROM leaderboard WHERE board = %s AND player_id = %s
        """, (run.board, run.player_id)).fetchone()
    return ScoreReceipt(best_score=best["score"])


@app.get("/v1/leaderboard")
def get_leaderboard(board: Board, limit: Annotated[int, Query(ge=1, le=20)] = 5) -> Leaderboard:
    with connect() as db:
        rows = db.execute("""
            SELECT 'Player-' || upper(left(player_id, 6)) AS name, score
            FROM leaderboard WHERE board = %s
            ORDER BY score DESC, updated_at, player_id
            LIMIT %s
        """, (board, limit)).fetchall()
    return Leaderboard(entries=[Entry(**row) for row in rows])
