-- Loan Management System PostgreSQL 16 Schema
-- Strictly derived from Data Sheet.xlsx and Standard Accounting Ledger Master specification.

CREATE OR REPLACE FUNCTION set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- 1. Standard Accounting Ledger Group (seed data only)
CREATE TABLE IF NOT EXISTS ledger_group (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    group_code VARCHAR(20) NOT NULL UNIQUE,
    group_name VARCHAR(150) NOT NULL UNIQUE,
    nature VARCHAR(30) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- 2. Standard Accounting Ledger Master (seed data only)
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

-- 3. Ledger Account (WPF CRUD screen)
CREATE TABLE IF NOT EXISTS ledger_account (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    account_name VARCHAR(150) NOT NULL UNIQUE,
    ledger_group_id BIGINT NOT NULL REFERENCES ledger_group(id) ON DELETE RESTRICT,
    ledger_master_id BIGINT NULL REFERENCES ledger_master(id) ON DELETE RESTRICT,
    opening_balance NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    opening_date DATE NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_ledger_account_name ON ledger_account (account_name);
CREATE INDEX IF NOT EXISTS idx_ledger_account_group_id ON ledger_account (ledger_group_id);
CREATE INDEX IF NOT EXISTS idx_ledger_account_master_id ON ledger_account (ledger_master_id);
CREATE INDEX IF NOT EXISTS idx_ledger_account_active ON ledger_account (is_active);

DROP TRIGGER IF EXISTS trg_ledger_account_updated_at ON ledger_account;
CREATE TRIGGER trg_ledger_account_updated_at
    BEFORE UPDATE ON ledger_account
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 4. Master --> Nominee
CREATE TABLE IF NOT EXISTS nominees (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    name VARCHAR(150) NOT NULL,
    age INTEGER NULL,
    father_husband VARCHAR(150) NULL,
    mobile VARCHAR(30) NULL,
    address TEXT NOT NULL,
    photo_path TEXT NULL,
    doc1_path TEXT NULL,
    remarks TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_nominees_name ON nominees (name);
CREATE INDEX IF NOT EXISTS idx_nominees_mobile ON nominees (mobile);

DROP TRIGGER IF EXISTS trg_nominees_updated_at ON nominees;
CREATE TRIGGER trg_nominees_updated_at
    BEFORE UPDATE ON nominees
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 5. Master --> Customer
CREATE TABLE IF NOT EXISTS customers (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    customer_id VARCHAR(30) NOT NULL UNIQUE,
    name VARCHAR(150) NOT NULL,
    date_of_birth DATE NULL,
    age INTEGER NULL,
    father_husband VARCHAR(150) NULL,
    mobile_1 VARCHAR(30) NULL,
    mobile_2 VARCHAR(30) NULL,
    temp_address TEXT NULL,
    permanent_address TEXT NOT NULL,
    photo_path TEXT NULL,
    doc1_path TEXT NULL,
    doc2_path TEXT NULL,
    doc3_path TEXT NULL,
    nominee_id BIGINT NULL REFERENCES nominees(id) ON DELETE RESTRICT,
    nominee_name VARCHAR(150) NOT NULL DEFAULT '',
    remarks TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_customers_name ON customers (name);
CREATE INDEX IF NOT EXISTS idx_customers_mobile_1 ON customers (mobile_1);
CREATE INDEX IF NOT EXISTS idx_customers_mobile_2 ON customers (mobile_2);
CREATE INDEX IF NOT EXISTS idx_customers_nominee_id ON customers (nominee_id);

DROP TRIGGER IF EXISTS trg_customers_updated_at ON customers;
CREATE TRIGGER trg_customers_updated_at
    BEFORE UPDATE ON customers
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 6. Master --> Plans
CREATE TABLE IF NOT EXISTS plans (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    name VARCHAR(100) NOT NULL UNIQUE,
    roi NUMERIC(18,4) NULL,
    duration INTEGER NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_plans_updated_at ON plans;
CREATE TRIGGER trg_plans_updated_at
    BEFORE UPDATE ON plans
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 7. Entry --> Loans
CREATE TABLE IF NOT EXISTS loans (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    loan_no VARCHAR(30) NOT NULL UNIQUE,
    customer_id BIGINT NOT NULL REFERENCES customers(id) ON DELETE RESTRICT,
    plan_id BIGINT NOT NULL REFERENCES plans(id) ON DELETE RESTRICT,
    plan_name VARCHAR(100) NOT NULL,
    loan_date DATE NOT NULL,
    first_due_date DATE NOT NULL,
    loan_amount NUMERIC(18,2) NOT NULL,
    deduction NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    doc_charges NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    cash_handover NUMERIC(18,2) NOT NULL,
    duration INTEGER NOT NULL,
    installment_amount NUMERIC(18,2) NOT NULL,
    handover_mode VARCHAR(150) NOT NULL,
    handover_ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT,
    handover_cash_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    handover_gpay_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    remarks TEXT NULL,
    status VARCHAR(20) NOT NULL DEFAULT 'ACTIVE' CHECK (status IN ('ACTIVE', 'CLOSED')),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_loans_customer_id ON loans (customer_id);
CREATE INDEX IF NOT EXISTS idx_loans_plan_id ON loans (plan_id);
CREATE INDEX IF NOT EXISTS idx_loans_loan_date ON loans (loan_date);
CREATE INDEX IF NOT EXISTS idx_loans_status ON loans (status);

DROP TRIGGER IF EXISTS trg_loans_updated_at ON loans;
CREATE TRIGGER trg_loans_updated_at
    BEFORE UPDATE ON loans
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 8. Installment Schedule
CREATE TABLE IF NOT EXISTS loan_installments (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    loan_id BIGINT NOT NULL REFERENCES loans(id) ON DELETE CASCADE,
    installment_no INTEGER NOT NULL,
    due_date DATE NOT NULL,
    due_amount NUMERIC(18,2) NOT NULL,
    paid_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    late_fee_paid NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    status VARCHAR(20) NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING', 'PARTIAL', 'PAID')),
    paid_date DATE NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_loan_installment UNIQUE (loan_id, installment_no)
);

CREATE INDEX IF NOT EXISTS idx_loan_installments_loan_id ON loan_installments (loan_id);
CREATE INDEX IF NOT EXISTS idx_loan_installments_due_date ON loan_installments (due_date);
CREATE INDEX IF NOT EXISTS idx_loan_installments_status ON loan_installments (status);

DROP TRIGGER IF EXISTS trg_loan_installments_updated_at ON loan_installments;
CREATE TRIGGER trg_loan_installments_updated_at
    BEFORE UPDATE ON loan_installments
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 9. Entry --> Receipts
CREATE TABLE IF NOT EXISTS receipts (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    receipt_no VARCHAR(30) NOT NULL UNIQUE,
    loan_id BIGINT NOT NULL REFERENCES loans(id) ON DELETE RESTRICT,
    customer_id BIGINT NOT NULL REFERENCES customers(id) ON DELETE RESTRICT,
    payment_date DATE NOT NULL,
    payment_mode VARCHAR(150) NOT NULL,
    payment_ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT,
    cash_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    gpay_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    bank_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    installment_paid_amount NUMERIC(18,2) NOT NULL,
    late_fee NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    total_amount NUMERIC(18,2) NOT NULL,
    receipt_customer_id VARCHAR(30) NOT NULL,
    receipt_customer_name VARCHAR(150) NOT NULL,
    receipt_customer_mobile VARCHAR(30) NULL,
    receipt_customer_address TEXT NOT NULL,
    receipt_loan_no VARCHAR(30) NOT NULL,
    receipt_plan_name VARCHAR(100) NOT NULL,
    receipt_loan_amount NUMERIC(18,2) NOT NULL,
    previous_paid_amount NUMERIC(18,2) NOT NULL,
    balance_after_payment NUMERIC(18,2) NOT NULL,
    remarks TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_receipts_loan_id ON receipts (loan_id);
CREATE INDEX IF NOT EXISTS idx_receipts_customer_id ON receipts (customer_id);
CREATE INDEX IF NOT EXISTS idx_receipts_payment_date ON receipts (payment_date);

DROP TRIGGER IF EXISTS trg_receipts_updated_at ON receipts;
CREATE TRIGGER trg_receipts_updated_at
    BEFORE UPDATE ON receipts
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 10. Receipt-to-Installment Allocation History
CREATE TABLE IF NOT EXISTS receipt_installment_allocations (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    receipt_id BIGINT NOT NULL REFERENCES receipts(id) ON DELETE CASCADE,
    installment_id BIGINT NOT NULL REFERENCES loan_installments(id) ON DELETE RESTRICT,
    allocated_amount NUMERIC(18,2) NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_receipt_alloc_receipt_id ON receipt_installment_allocations (receipt_id);
CREATE INDEX IF NOT EXISTS idx_receipt_alloc_installment_id ON receipt_installment_allocations (installment_id);

CREATE TABLE IF NOT EXISTS ledger_transactions (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    transaction_date DATE NOT NULL,
    voucher_type VARCHAR(30) NOT NULL CHECK (voucher_type IN ('LOAN_DISBURSEMENT', 'RECEIPT_COLLECTION')),
    voucher_no VARCHAR(30) NOT NULL,
    loan_id BIGINT NULL REFERENCES loans(id) ON DELETE CASCADE,
    receipt_id BIGINT NULL REFERENCES receipts(id) ON DELETE CASCADE,
    customer_id BIGINT NULL REFERENCES customers(id) ON DELETE SET NULL,
    ledger_account_id BIGINT NULL REFERENCES ledger_account(id) ON DELETE RESTRICT,
    ledger_account_name VARCHAR(150) NOT NULL,
    from_account_name VARCHAR(150) NULL,
    to_account_name VARCHAR(150) NULL,
    entry_type VARCHAR(10) NOT NULL CHECK (entry_type IN ('DEBIT', 'CREDIT')),
    debit_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    credit_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    narration TEXT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_ledger_tx_date ON ledger_transactions (transaction_date);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_loan_id ON ledger_transactions (loan_id);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_receipt_id ON ledger_transactions (receipt_id);
CREATE INDEX IF NOT EXISTS idx_ledger_tx_account_id ON ledger_transactions (ledger_account_id);

-- 11. Application Users (Login)
CREATE TABLE IF NOT EXISTS app_users (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    username VARCHAR(80) NOT NULL UNIQUE,
    full_name VARCHAR(150) NOT NULL,
    role VARCHAR(30) NOT NULL DEFAULT 'ADMIN',
    password_hash VARCHAR(256) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    last_login_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_app_users_updated_at ON app_users;
CREATE TRIGGER trg_app_users_updated_at
    BEFORE UPDATE ON app_users
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();

-- 12. Trial & License State
CREATE TABLE IF NOT EXISTS app_license (
    id BIGINT PRIMARY KEY GENERATED ALWAYS AS IDENTITY,
    installation_id VARCHAR(64) NOT NULL UNIQUE,
    trial_days INTEGER NOT NULL DEFAULT 15 CHECK (trial_days IN (15, 30)),
    trial_started_at DATE NOT NULL,
    trial_ends_at DATE NOT NULL,
    license_status VARCHAR(20) NOT NULL DEFAULT 'TRIAL' CHECK (license_status IN ('TRIAL', 'LICENSED', 'EXPIRED')),
    license_key TEXT NULL,
    licensed_to VARCHAR(150) NULL,
    license_issued_at DATE NULL,
    license_expires_at DATE NULL,
    last_verified_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

DROP TRIGGER IF EXISTS trg_app_license_updated_at ON app_license;
CREATE TRIGGER trg_app_license_updated_at
    BEFORE UPDATE ON app_license
    FOR EACH ROW
    EXECUTE FUNCTION set_updated_at();
