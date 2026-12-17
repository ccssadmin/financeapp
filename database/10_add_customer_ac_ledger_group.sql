-- Idempotent script to add 'Customer A/c' to ledger_group

INSERT INTO ledger_group (group_code, group_name, nature, is_active)
VALUES ('G023', 'Customer A/c', 'Asset', TRUE)
ON CONFLICT (group_code) DO UPDATE
SET group_name = EXCLUDED.group_name,
    nature = EXCLUDED.nature,
    is_active = TRUE;
