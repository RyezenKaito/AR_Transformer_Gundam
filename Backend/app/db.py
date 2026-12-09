import os
import json
from contextlib import contextmanager
from psycopg.rows import dict_row
from psycopg_pool import ConnectionPool

DATABASE_URL = os.getenv(
    "DATABASE_URL",
    "postgresql://gundam:gundam_secret@db:5432/gundam_ar",
)

pool: ConnectionPool | None = None


def init_pool() -> ConnectionPool:
    global pool
    if pool is None:
        pool = ConnectionPool(
            conninfo=DATABASE_URL,
            min_size=1,
            max_size=10,
            kwargs={"row_factory": dict_row, "autocommit": False},
        )
    return pool


def close_pool() -> None:
    global pool
    if pool is not None:
        pool.close()
        pool = None


@contextmanager
def get_conn():
    p = init_pool()
    with p.connection() as conn:
        try:
            yield conn
            conn.commit()
        except Exception:
            conn.rollback()
            raise


DEFAULT_LIVE_CONFIG = {
    "eventTitle": "SIGNAL FROM ORBIT",
    "eventBanner": "SECTOR 07 CLOUD SYNC ACTIVE",
    "creditRewardMultiplier": 1.0,
    "maintenanceMode": False,
    "motd": "Connected to AR Transformer Gundam Cloud Backend.",
}


def init_schema() -> None:
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute(
                """
                CREATE TABLE IF NOT EXISTS players (
                    player_id TEXT PRIMARY KEY,
                    commander_name TEXT NOT NULL DEFAULT 'AntAkA',
                    save_data JSONB NOT NULL,
                    version INTEGER NOT NULL DEFAULT 1,
                    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS transactions (
                    id SERIAL PRIMARY KEY,
                    player_id TEXT NOT NULL,
                    tx_type TEXT NOT NULL,
                    claim_id TEXT UNIQUE,
                    summary TEXT NOT NULL,
                    payload JSONB NOT NULL DEFAULT '{}'::jsonb,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE INDEX IF NOT EXISTS idx_transactions_player_created
                    ON transactions (player_id, created_at DESC);

                CREATE TABLE IF NOT EXISTS live_config (
                    key TEXT PRIMARY KEY,
                    value JSONB NOT NULL,
                    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                CREATE TABLE IF NOT EXISTS accounts (
                    player_id TEXT PRIMARY KEY,
                    username_lower TEXT UNIQUE NOT NULL,
                    username_display TEXT NOT NULL,
                    password_hash TEXT NOT NULL,
                    password_salt TEXT NOT NULL,
                    commander_name TEXT NOT NULL DEFAULT 'Pilot',
                    tutorial_status TEXT NOT NULL DEFAULT 'pending',
                    tutorial_flags JSONB NOT NULL DEFAULT '[]'::jsonb,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                    last_login_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );

                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS role TEXT NOT NULL DEFAULT 'user';
                ALTER TABLE accounts ADD COLUMN IF NOT EXISTS session_id TEXT;

                CREATE INDEX IF NOT EXISTS idx_accounts_username_lower
                    ON accounts (username_lower);
                CREATE TABLE IF NOT EXISTS feedback_reports (
                    id SERIAL PRIMARY KEY,
                    player_id TEXT NOT NULL,
                    description TEXT NOT NULL,
                    diagnostics TEXT NOT NULL,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                );
                """
            )
            cur.execute(
                """
                INSERT INTO live_config (key, value)
                VALUES ('global', %s::jsonb)
                ON CONFLICT (key) DO NOTHING;
                """,
                (json.dumps(DEFAULT_LIVE_CONFIG),),
            )
