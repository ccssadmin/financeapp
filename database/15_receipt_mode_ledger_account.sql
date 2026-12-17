-- Idempotent migration: allow receipts.payment_mode to store any Ledger Account name
-- from Cash-in-Hand / Bank Accounts and link payment_ledger_account_id.

ALTER TABLE receipts
    ALTER COLUMN payment_mode TYPE VARCHAR(150);

ALTER TABLE receipts
    DROP CONSTRAINT IF EXISTS receipts_payment_mode_check;

ALTER TABLE receipts
    ADD COLUMN IF NOT EXISTS payment_ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT;

CREATE INDEX IF NOT EXISTS idx_receipts_payment_ledger_account_id ON receipts (payment_ledger_account_id);
