-- Idempotent non-destructive migration from single-level ledger_group/ledgers
-- to standard 3-level accounting hierarchy: ledger_group -> ledger_master -> ledger_account.
-- Preserves all existing records and historical IDs.

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- 1. Upgrade ledger_group in-place without deleting existing rows
ALTER TABLE ledger_group
    ALTER COLUMN group_name TYPE VARCHAR(150);

ALTER TABLE ledger_group
    ADD COLUMN IF NOT EXISTS group_code VARCHAR(20);

ALTER TABLE ledger_group
    ADD COLUMN IF NOT EXISTS nature VARCHAR(30);

ALTER TABLE ledger_group
    ADD COLUMN IF NOT EXISTS is_active BOOLEAN NOT NULL DEFAULT TRUE;

ALTER TABLE ledger_group
    ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP;

-- Preserve pre-migration 'Cash in Hand A/c' group row (historical ID intact) as inactive legacy entry
-- because 'Cash in Hand A/c' is now a Ledger Master under group G018 ('Cash-in-Hand').
UPDATE ledger_group
SET group_code = 'LEGACY_' || id,
    nature = COALESCE(nature, 'Asset'),
    is_active = FALSE
WHERE group_name = 'Cash in Hand A/c'
  AND (group_code IS NULL OR group_code = '');

UPDATE ledger_group
SET group_code = 'LEGACY_' || id
WHERE group_code IS NULL OR group_code = '';

UPDATE ledger_group
SET nature = 'Asset'
WHERE nature IS NULL OR nature = '';

ALTER TABLE ledger_group
    ALTER COLUMN group_code SET NOT NULL;

ALTER TABLE ledger_group
    ALTER COLUMN nature SET NOT NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'uq_ledger_group_code'
    ) THEN
        ALTER TABLE ledger_group ADD CONSTRAINT uq_ledger_group_code UNIQUE (group_code);
    END IF;
END $$;

-- 2. Create ledger_master
CREATE TABLE IF NOT EXISTS ledger_master (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    master_code VARCHAR(30) NOT NULL UNIQUE,
    master_name VARCHAR(150) NOT NULL,
    ledger_group_id BIGINT NOT NULL REFERENCES ledger_group(id) ON DELETE RESTRICT,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_ledger_master_group_name UNIQUE (ledger_group_id, master_name)
);

CREATE INDEX IF NOT EXISTS idx_ledger_master_group_id ON ledger_master (ledger_group_id);
CREATE INDEX IF NOT EXISTS idx_ledger_master_name ON ledger_master (master_name);

-- 3. Create ledger_account
CREATE TABLE IF NOT EXISTS ledger_account (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    account_name VARCHAR(150) NOT NULL UNIQUE,
    ledger_master_id BIGINT NOT NULL REFERENCES ledger_master(id) ON DELETE RESTRICT,
    opening_balance NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    opening_date DATE NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_ledger_account_name ON ledger_account (account_name);
CREATE INDEX IF NOT EXISTS idx_ledger_account_master_id ON ledger_account (ledger_master_id);
CREATE INDEX IF NOT EXISTS idx_ledger_account_active ON ledger_account (is_active);

DROP TRIGGER IF EXISTS trg_ledger_account_updated_at ON ledger_account;
CREATE TRIGGER trg_ledger_account_updated_at
    BEFORE UPDATE ON ledger_account
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();
