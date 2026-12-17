-- Idempotent standard master seed script
-- Seeds:
--   1. Standard Accounting Ledger Groups (G001 - G022)
--   2. Standard Accounting Ledger Masters mapped to Ledger Groups
--   3. Excel Plans (Daily, Weekly)
-- Preserves existing records and historical IDs; avoids duplicates on repeated runs.

-- 1. Ledger Group Standard Master Data (22 Groups)
INSERT INTO ledger_group (group_code, group_name, nature, is_active)
VALUES
    ('G001', 'Capital Account', 'Liability', TRUE),
    ('G002', 'Current Liabilities', 'Liability', TRUE),
    ('G003', 'Loans (Liability)', 'Liability', TRUE),
    ('G004', 'Suspense Account', 'Liability', TRUE),
    ('G005', 'Fixed Assets', 'Asset', TRUE),
    ('G006', 'Investments', 'Asset', TRUE),
    ('G007', 'Current Assets', 'Asset', TRUE),
    ('G008', 'Loans & Advances (Asset)', 'Asset', TRUE),
    ('G009', 'Branch / Divisions', 'Liability', TRUE),
    ('G010', 'Sales Accounts', 'Income', TRUE),
    ('G011', 'Purchase Accounts', 'Expense', TRUE),
    ('G012', 'Direct Incomes', 'Income', TRUE),
    ('G013', 'Direct Expenses', 'Expense', TRUE),
    ('G014', 'Indirect Incomes', 'Income', TRUE),
    ('G015', 'Indirect Expenses', 'Expense', TRUE),
    ('G016', 'Duties & Taxes', 'Liability', TRUE),
    ('G017', 'Bank Accounts', 'Asset', TRUE),
    ('G018', 'Cash-in-Hand', 'Asset', TRUE),
    ('G019', 'Deposits (Asset)', 'Asset', TRUE),
    ('G020', 'Provisions', 'Liability', TRUE),
    ('G021', 'Reserves & Surplus', 'Liability', TRUE),
    ('G022', 'Miscellaneous Expenses (Asset)', 'Asset', TRUE),
    ('G023', 'Customer A/c', 'Asset', TRUE)
ON CONFLICT (group_code) DO UPDATE
SET group_name = EXCLUDED.group_name,
    nature = EXCLUDED.nature,
    is_active = TRUE;

-- 2. Ledger Master Standard Master Data (93 Masters)
WITH master_seed(master_code, group_code, master_name) AS (
    VALUES
        -- Capital Account (G001)
        ('LM_G001_01', 'G001', 'Owner''s Capital'),
        ('LM_G001_02', 'G001', 'Partner''s Capital'),
        ('LM_G001_03', 'G001', 'Drawings'),
        ('LM_G001_04', 'G001', 'Retained Earnings'),

        -- Current Liabilities (G002)
        ('LM_G002_01', 'G002', 'Sundry Creditors'),
        ('LM_G002_02', 'G002', 'Outstanding Expenses'),
        ('LM_G002_03', 'G002', 'Accrued Expenses'),
        ('LM_G002_04', 'G002', 'Salary Payable'),
        ('LM_G002_05', 'G002', 'Rent Payable'),
        ('LM_G002_06', 'G002', 'Other Current Liabilities'),

        -- Loans (Liability) (G003)
        ('LM_G003_01', 'G003', 'Secured Loans'),
        ('LM_G003_02', 'G003', 'Unsecured Loans'),
        ('LM_G003_03', 'G003', 'Bank Loan'),
        ('LM_G003_04', 'G003', 'Vehicle Loan'),

        -- Fixed Assets (G005)
        ('LM_G005_01', 'G005', 'Land'),
        ('LM_G005_02', 'G005', 'Building'),
        ('LM_G005_03', 'G005', 'Plant & Machinery'),
        ('LM_G005_04', 'G005', 'Furniture & Fixtures'),
        ('LM_G005_05', 'G005', 'Computers'),
        ('LM_G005_06', 'G005', 'Vehicles'),
        ('LM_G005_07', 'G005', 'Office Equipment'),
        ('LM_G005_08', 'G005', 'Accumulated Depreciation'),

        -- Investments (G006)
        ('LM_G006_01', 'G006', 'Fixed Deposits'),
        ('LM_G006_02', 'G006', 'Shares'),
        ('LM_G006_03', 'G006', 'Mutual Funds'),
        ('LM_G006_04', 'G006', 'Other Investments'),

        -- Current Assets (G007)
        ('LM_G007_01', 'G007', 'Sundry Debtors'),
        ('LM_G007_02', 'G007', 'Stock-in-Hand'),
        ('LM_G007_03', 'G007', 'Cash Equivalents'),
        ('LM_G007_04', 'G007', 'Prepaid Expenses'),
        ('LM_G007_05', 'G007', 'Other Current Assets'),

        -- Loans & Advances (Asset) (G008)
        ('LM_G008_01', 'G008', 'Loans Given'),
        ('LM_G008_02', 'G008', 'Employee Advances'),
        ('LM_G008_03', 'G008', 'Supplier Advances'),
        ('LM_G008_04', 'G008', 'Customer Advances'),
        ('LM_G008_05', 'G008', 'Security Deposits Recoverable'),

        -- Sales Accounts (G010)
        ('LM_G010_01', 'G010', 'Sales'),
        ('LM_G010_02', 'G010', 'Service Income'),
        ('LM_G010_03', 'G010', 'Other Sales'),

        -- Purchase Accounts (G011)
        ('LM_G011_01', 'G011', 'Purchases'),
        ('LM_G011_02', 'G011', 'Purchase Returns'),
        ('LM_G011_03', 'G011', 'Material Purchases'),

        -- Direct Incomes (G012)
        ('LM_G012_01', 'G012', 'Direct Income'),
        ('LM_G012_02', 'G012', 'Job Work Income'),

        -- Direct Expenses (G013)
        ('LM_G013_01', 'G013', 'Wages'),
        ('LM_G013_02', 'G013', 'Freight Inward'),
        ('LM_G013_03', 'G013', 'Direct Labour'),
        ('LM_G013_04', 'G013', 'Manufacturing Expenses'),

        -- Indirect Incomes (G014)
        ('LM_G014_01', 'G014', 'Interest Received'),
        ('LM_G014_02', 'G014', 'Commission Received'),
        ('LM_G014_03', 'G014', 'Other Income'),
        ('LM_G014_04', 'G014', 'Discount Received'),

        -- Indirect Expenses (G015)
        ('LM_G015_01', 'G015', 'Salary'),
        ('LM_G015_02', 'G015', 'Office Rent'),
        ('LM_G015_03', 'G015', 'Electricity Charges'),
        ('LM_G015_04', 'G015', 'Telephone Expenses'),
        ('LM_G015_05', 'G015', 'Internet Expenses'),
        ('LM_G015_06', 'G015', 'Travelling Expenses'),
        ('LM_G015_07', 'G015', 'Printing & Stationery'),
        ('LM_G015_08', 'G015', 'Bank Charges'),
        ('LM_G015_09', 'G015', 'Repairs & Maintenance'),
        ('LM_G015_10', 'G015', 'Advertisement Expenses'),
        ('LM_G015_11', 'G015', 'Insurance Expenses'),
        ('LM_G015_12', 'G015', 'Professional Fees'),
        ('LM_G015_13', 'G015', 'Depreciation'),
        ('LM_G015_14', 'G015', 'Interest Paid'),

        -- Duties & Taxes (G016)
        ('LM_G016_01', 'G016', 'GST Payable'),
        ('LM_G016_02', 'G016', 'CGST'),
        ('LM_G016_03', 'G016', 'SGST'),
        ('LM_G016_04', 'G016', 'IGST'),
        ('LM_G016_05', 'G016', 'TDS Payable'),
        ('LM_G016_06', 'G016', 'Other Taxes'),

        -- Bank Accounts (G017)
        ('LM_G017_01', 'G017', 'Bank Account'),
        ('LM_G017_02', 'G017', 'Savings Account'),
        ('LM_G017_03', 'G017', 'Current Account'),
        ('LM_G017_04', 'G017', 'Bank Overdraft'),

        -- Cash-in-Hand (G018)
        ('LM_G018_01', 'G018', 'Cash in Hand A/c'),
        ('LM_G018_02', 'G018', 'Petty Cash'),
        ('LM_G018_03', 'G018', 'Cash Collection'),
        ('LM_G018_04', 'G018', 'GPAY'),
        ('LM_G018_05', 'G018', 'Other Digital Collections'),

        -- Deposits (Asset) (G019)
        ('LM_G019_01', 'G019', 'Rental Deposit'),
        ('LM_G019_02', 'G019', 'Electricity Deposit'),
        ('LM_G019_03', 'G019', 'Security Deposit'),

        -- Provisions (G020)
        ('LM_G020_01', 'G020', 'Provision for Tax'),
        ('LM_G020_02', 'G020', 'Provision for Expenses'),
        ('LM_G020_03', 'G020', 'Provision for Doubtful Debts'),

        -- Reserves & Surplus (G021)
        ('LM_G021_01', 'G021', 'General Reserve'),
        ('LM_G021_02', 'G021', 'Capital Reserve'),
        ('LM_G021_03', 'G021', 'Other Reserves'),

        -- Miscellaneous Expenses (Asset) (G022)
        ('LM_G022_01', 'G022', 'Preliminary Expenses'),
        ('LM_G022_02', 'G022', 'Deferred Expenses'),
        ('LM_G022_03', 'G022', 'Other Miscellaneous Expenses')
)
INSERT INTO ledger_master (master_code, master_name, ledger_group_id, is_active)
SELECT ms.master_code, ms.master_name, lg.id, TRUE
FROM master_seed ms
INNER JOIN ledger_group lg ON lg.group_code = ms.group_code
ON CONFLICT (master_code) DO UPDATE
SET master_name = EXCLUDED.master_name,
    ledger_group_id = EXCLUDED.ledger_group_id,
    is_active = TRUE;

-- 3. Preserve and migrate any pre-existing records from legacy 'ledgers' table (if present)
DO $$
DECLARE
    cash_master_id BIGINT;
BEGIN
    IF EXISTS (
        SELECT 1 FROM information_schema.tables
        WHERE table_schema = 'public' AND table_name = 'ledgers'
    ) THEN
        SELECT lm.id INTO cash_master_id
        FROM ledger_master lm
        WHERE lm.master_code = 'LM_G018_01';

        IF cash_master_id IS NOT NULL THEN
            INSERT INTO ledger_account (account_name, ledger_master_id, opening_balance, opening_date, is_active)
            SELECT l.ledger_name, cash_master_id, l.opening_balance, l.ledger_date, TRUE
            FROM ledgers l
            ON CONFLICT (account_name) DO NOTHING;
        END IF;
    END IF;
END $$;

-- 4. Plans (from Data Sheet.xlsx)
INSERT INTO plans (name, roi, duration)
VALUES
    ('Daily', 0.0200, 100),
    ('Weekly', NULL, 10)
ON CONFLICT (name) DO NOTHING;

-- 5. Sample Nominee & Customer (from Data Sheet.xlsx)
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
ON CONFLICT (customer_id) DO NOTHING;

UPDATE customers c
SET nominee_id = (SELECT id FROM nominees WHERE name = 'Saravanan' ORDER BY id LIMIT 1)
WHERE c.customer_id = 'CUS01'
  AND c.nominee_id IS NULL;

-- 6. Default Payment Modes & Bank Ledger Accounts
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
