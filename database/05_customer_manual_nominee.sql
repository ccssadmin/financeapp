-- Idempotent migration to support manual text entry for Customer Nominee.
-- Preserves any existing nominee_id links by backfilling nominee_name.

ALTER TABLE customers
    ADD COLUMN IF NOT EXISTS nominee_name VARCHAR(150);

UPDATE customers c
SET nominee_name = n.name
FROM nominees n
WHERE c.nominee_id = n.id
  AND (c.nominee_name IS NULL OR c.nominee_name = '');

UPDATE customers
SET nominee_name = ''
WHERE nominee_name IS NULL;

ALTER TABLE customers
    ALTER COLUMN nominee_name SET NOT NULL;

ALTER TABLE customers
    ALTER COLUMN nominee_id DROP NOT NULL;
