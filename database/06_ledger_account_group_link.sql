-- Idempotent migration to allow Ledger Account to link directly to Ledger Group
-- (since Ledger Master dropdown was removed from the WPF Ledger screen).

ALTER TABLE ledger_account
    ADD COLUMN IF NOT EXISTS ledger_group_id BIGINT NULL REFERENCES ledger_group(id) ON DELETE RESTRICT;

UPDATE ledger_account la
SET ledger_group_id = lm.ledger_group_id
FROM ledger_master lm
WHERE la.ledger_master_id = lm.id
  AND la.ledger_group_id IS NULL;

ALTER TABLE ledger_account
    ALTER COLUMN ledger_master_id DROP NOT NULL;

CREATE INDEX IF NOT EXISTS idx_ledger_account_group_id ON ledger_account (ledger_group_id);
