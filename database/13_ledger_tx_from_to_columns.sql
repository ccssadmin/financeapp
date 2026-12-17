-- Idempotent migration: add from_account_name and to_account_name to ledger_transactions for Day Book reporting.

ALTER TABLE ledger_transactions
    ADD COLUMN IF NOT EXISTS from_account_name VARCHAR(150) NULL,
    ADD COLUMN IF NOT EXISTS to_account_name VARCHAR(150) NULL;
