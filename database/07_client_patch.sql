-- Clean idempotent client patch script
-- Applies ONLY the Ledger Account group-link schema change and Nominee/Customer seed
-- WITHOUT touching ledger_group or ledger_master records.

-- 1. Link ledger_account directly to ledger_group and make ledger_master_id optional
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

-- 2. Ensure sample Nominee (Saravanan) and Customer (CUS01 - Ramesh) linkage
INSERT INTO nominees (name, age, father_husband, mobile, address, remarks)
SELECT 'Saravanan', 45, 'Manoharan', '9885622014', '61, Bazare Street, Saidapet -600010', 'Verified'
WHERE NOT EXISTS (SELECT 1 FROM nominees WHERE name = 'Saravanan');

INSERT INTO customers (
    customer_id, name, date_of_birth, age, father_husband,
    mobile_1, mobile_2, temp_address, permanent_address,
    nominee_id, nominee_name, remarks)
SELECT
    'CUS01',
    'Ramesh',
    DATE '1990-10-02',
    36,
    'Balaji',
    '9840012345',
    '9840012365',
    '65/32, Pillayar Kovil Street, Saidapet -600010',
    '90, North mada Street, Madurai -625001',
    (SELECT id FROM nominees WHERE name = 'Saravanan' ORDER BY id LIMIT 1),
    'Saravanan',
    'He is capable to pay the Loan'
WHERE NOT EXISTS (SELECT 1 FROM customers WHERE customer_id = 'CUS01');

UPDATE customers
SET nominee_id = (SELECT id FROM nominees WHERE name = 'Saravanan' ORDER BY id LIMIT 1)
WHERE customer_id = 'CUS01'
  AND nominee_id IS NULL;
