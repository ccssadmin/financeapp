-- Idempotent migration: add remarks column to loans for GPAY / Bank transaction numbers.

ALTER TABLE loans
    ADD COLUMN IF NOT EXISTS remarks TEXT NULL;
