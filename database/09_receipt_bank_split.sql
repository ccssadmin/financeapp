-- Idempotent migration to support Bank split payments (Cash / GPay / Bank / Split) in receipts.

ALTER TABLE receipts
    ADD COLUMN IF NOT EXISTS bank_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00;

ALTER TABLE receipts
    DROP CONSTRAINT IF EXISTS receipts_payment_mode_check;

ALTER TABLE receipts
    ADD CONSTRAINT receipts_payment_mode_check
    CHECK (payment_mode IN ('CASH', 'GPAY', 'BANK', 'BOTH', 'SPLIT'));
