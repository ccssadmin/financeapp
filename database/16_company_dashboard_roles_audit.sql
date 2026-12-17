-- 16: Company Profile, Role Menu Permissions, and Audit Columns (created_by / updated_by) across all tables

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- 1. Company Profile table (Shop Name, TIN, PAN, GSTIN, Address, Contact, etc.)
CREATE TABLE IF NOT EXISTS company_profile (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    shop_name VARCHAR(150) NOT NULL,
    tagline VARCHAR(200) NULL,
    address VARCHAR(500) NULL,
    city VARCHAR(100) NULL,
    state VARCHAR(100) NULL,
    pincode VARCHAR(20) NULL,
    phone VARCHAR(30) NULL,
    mobile VARCHAR(20) NULL,
    email VARCHAR(150) NULL,
    website VARCHAR(150) NULL,
    tin_number VARCHAR(50) NULL,
    pan_number VARCHAR(20) NULL,
    gstin_number VARCHAR(30) NULL,
    registration_number VARCHAR(60) NULL,
    financial_year_start DATE NULL,
    logo_path VARCHAR(500) NULL,
    created_by VARCHAR(100) NOT NULL DEFAULT 'SYSTEM',
    updated_by VARCHAR(100) NOT NULL DEFAULT 'SYSTEM',
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_company_profile_updated_at ON company_profile;
CREATE TRIGGER trg_company_profile_updated_at
    BEFORE UPDATE ON company_profile
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

INSERT INTO company_profile (shop_name, tagline, address, city, state, pincode, phone, mobile, email, tin_number, pan_number, gstin_number, created_by, updated_by)
SELECT 'Loan Management Finance', 'Trusted Daily & Weekly Micro Finance', 'Main Bazaar Street', 'Chennai', 'Tamil Nadu', '600001', '044-25001234', '9840012345', 'info@loanfinance.local', '33000000001', 'ABCDE1234F', '33ABCDE1234F1Z5', 'SYSTEM', 'SYSTEM'
WHERE NOT EXISTS (SELECT 1 FROM company_profile);

-- 2. Role Menu Permissions table (Admin vs User menu access control)
CREATE TABLE IF NOT EXISTS role_menu_permissions (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    role VARCHAR(30) NOT NULL,
    module_key VARCHAR(50) NOT NULL,
    module_label VARCHAR(100) NOT NULL,
    is_allowed BOOLEAN NOT NULL DEFAULT TRUE,
    created_by VARCHAR(100) NOT NULL DEFAULT 'SYSTEM',
    updated_by VARCHAR(100) NOT NULL DEFAULT 'SYSTEM',
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_role_menu_permissions UNIQUE (role, module_key)
);

DROP TRIGGER IF EXISTS trg_role_menu_permissions_updated_at ON role_menu_permissions;
CREATE TRIGGER trg_role_menu_permissions_updated_at
    BEFORE UPDATE ON role_menu_permissions
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

INSERT INTO role_menu_permissions (role, module_key, module_label, is_allowed, created_by, updated_by) VALUES
    ('ADMIN', 'Dashboard', '0. Dashboard', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Customer', '1. Customer', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Nominee', '2. Nominee', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Plans', '3. Plans', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Ledger', '4. Ledger', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Loans', '5. Loans', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Receipts', '6. Receipts', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Reports', '7. Reports', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'Maintenance', '8. Backup & Cleanup', TRUE, 'SYSTEM', 'SYSTEM'),
    ('ADMIN', 'CompanyUsers', '9. Company & Users', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Dashboard', '0. Dashboard', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Customer', '1. Customer', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Nominee', '2. Nominee', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Plans', '3. Plans', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Ledger', '4. Ledger', FALSE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Loans', '5. Loans', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Receipts', '6. Receipts', TRUE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Reports', '7. Reports', FALSE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'Maintenance', '8. Backup & Cleanup', FALSE, 'SYSTEM', 'SYSTEM'),
    ('USER', 'CompanyUsers', '9. Company & Users', FALSE, 'SYSTEM', 'SYSTEM')
ON CONFLICT (role, module_key) DO NOTHING;

-- 3. Add audit columns (created_by, updated_by, created_at, updated_at) to ALL existing tables
DO $$
DECLARE
    tbl TEXT;
    tables_list TEXT[] := ARRAY[
        'app_license',
        'app_users',
        'customers',
        'ledger_account',
        'ledger_group',
        'ledger_master',
        'ledger_transactions',
        'ledgers',
        'loan_installments',
        'loans',
        'nominees',
        'plans',
        'receipt_installment_allocations',
        'receipts'
    ];
BEGIN
    FOREACH tbl IN ARRAY tables_list LOOP
        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = tbl) THEN
            EXECUTE format('ALTER TABLE %I ADD COLUMN IF NOT EXISTS created_by VARCHAR(100) NOT NULL DEFAULT ''SYSTEM''', tbl);
            EXECUTE format('ALTER TABLE %I ADD COLUMN IF NOT EXISTS updated_by VARCHAR(100) NOT NULL DEFAULT ''SYSTEM''', tbl);
            EXECUTE format('ALTER TABLE %I ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP', tbl);
            EXECUTE format('ALTER TABLE %I ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP', tbl);
        END IF;
    END LOOP;
END $$;
