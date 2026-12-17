-- Idempotent seed script for default payment modes (Cash-in-Hand) and banks (Bank Accounts)
-- Preserves any existing accounts and balances.

WITH account_seed(account_name, group_code) AS (
    VALUES
        ('CASH', 'G018'),
        ('GPAY', 'G018'),
        ('SBI Bank', 'G017'),
        ('HDFC Bank', 'G017'),
        ('ICICI Bank', 'G017'),
        ('Indian Bank', 'G017'),
        ('Axis Bank', 'G017')
)
INSERT INTO ledger_account (account_name, ledger_group_id, opening_balance, opening_date, is_active)
SELECT s.account_name, lg.id, 0.00, CURRENT_DATE, TRUE
FROM account_seed s
INNER JOIN ledger_group lg ON lg.group_code = s.group_code
ON CONFLICT (account_name) DO NOTHING;
