-- Idempotent migration:
-- 1. Allow loans.handover_mode to store any Ledger Account name from Cash-in-Hand / Bank Accounts
--    and store optional handover_ledger_account_id FK.
-- 2. Create ledger_transactions table to log all Loan and Receipt transactions for Day Book reporting.

ALTER TABLE loans
    ALTER COLUMN handover_mode TYPE VARCHAR(150);

ALTER TABLE loans
    DROP CONSTRAINT IF EXISTS loans_handover_mode_check;

ALTER TABLE loans
    ADD COLUMN IF NOT EXISTS handover_ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT;

CREATE INDEX IF NOT EXISTS idx_loans_handover_ledger_account_id ON loans (handover_ledger_account_id);

CREATE TABLE IF NOT EXISTS ledger_transactions (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    transaction_date DATE NOT NULL,
    voucher_type VARCHAR(30) NOT NULL CHECK (voucher_type IN ('LOAN_DISBURSEMENT', 'RECEIPT_COLLECTION')),
    voucher_no VARCHAR(30) NOT NULL,
    loan_id BIGINT NULL REFERENCES loans(id) ON DELETE CASCADE,
    receipt_id BIGINT NULL REFERENCES receipts(id) ON DELETE CASCADE,
    customer_id BIGINT NULL REFERENCES customers(id) ON DELETE SET NULL,
    ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT,
    ledger_account_name VARCHAR(150) NOT NULL,
    entry_type VARCHAR(10) NOT NULL CHECK (entry_type IN ('DEBIT', 'CREDIT')),
    debit_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    credit_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    narration TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_ledger_tx_date ON ledger_transactions (transaction_date);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_loan_id ON ledger_transactions (loan_id);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_receipt_id ON ledger_transactions (receipt_id);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_account_id ON ledger_transactions (ledger_account_id);
