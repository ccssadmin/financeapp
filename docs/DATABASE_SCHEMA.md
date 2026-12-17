# Database Schema (`loan_management_db`)

Database engine: **PostgreSQL 16**  
Scripts location: `database/`

## Setup Order

1. `database/01_create_database.sql` — creates `loan_management_db` if it does not exist.
2. `database/02_schema.sql` — creates trigger function `set_updated_at()`, tables, foreign keys, unique constraints, check constraints, and indexes.
3. `database/04_ledger_hierarchy_migration.sql` — idempotent non-destructive migration for existing databases upgrading `ledger_group` and adding `ledger_master` + `ledger_account`.
4. `database/03_seed.sql` — inserts all 22 `ledger_group` rows (`G001`–`G022`), 93 `ledger_master` rows, and `plans` (`Daily`, `Weekly`) idempotently.

## Tables Overview

### 1. `ledger_group` (seed data only)
Standard accounting group master (`G001`–`G022`).

| Column | Type | Constraints |
|---|---|---|
| `id` | `BIGINT` | `PRIMARY KEY GENERATED ALWAYS AS IDENTITY` |
| `group_code` | `VARCHAR(20)` | `NOT NULL UNIQUE` |
| `group_name` | `VARCHAR(150)` | `NOT NULL UNIQUE` |
| `nature` | `VARCHAR(30)` | `NOT NULL` |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT TRUE` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT CURRENT_TIMESTAMP` |

### 2. `ledger_master` (seed data only)
Standard accounting ledger masters mapped to `ledger_group` (93 seeded records).

| Column | Type | Constraints |
|---|---|---|
| `id` | `BIGINT` | `PRIMARY KEY GENERATED ALWAYS AS IDENTITY` |
| `master_code` | `VARCHAR(30)` | `NOT NULL UNIQUE` |
| `master_name` | `VARCHAR(150)` | `NOT NULL` |
| `ledger_group_id` | `BIGINT` | `NOT NULL REFERENCES ledger_group(id) ON DELETE RESTRICT` |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT TRUE` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT CURRENT_TIMESTAMP` |

Unique constraint: `(ledger_group_id, master_name)`. Indexes: `idx_ledger_master_group_id`, `idx_ledger_master_name`.

### 3. `ledger_account` (WPF CRUD screen)
User-managed ledger accounts linked to `ledger_master`.

| Column | Type | Constraints |
|---|---|---|
| `id` | `BIGINT` | `PRIMARY KEY GENERATED ALWAYS AS IDENTITY` |
| `account_name` | `VARCHAR(150)` | `NOT NULL UNIQUE` |
| `ledger_master_id` | `BIGINT` | `NOT NULL REFERENCES ledger_master(id) ON DELETE RESTRICT` |
| `opening_balance` | `NUMERIC(18,2)` | `NOT NULL DEFAULT 0.00` |
| `opening_date` | `DATE` | `NULL` |
| `is_active` | `BOOLEAN` | `NOT NULL DEFAULT TRUE` |
| `created_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT CURRENT_TIMESTAMP` |
| `updated_at` | `TIMESTAMPTZ` | `NOT NULL DEFAULT CURRENT_TIMESTAMP` |

Indexes: `idx_ledger_account_name`, `idx_ledger_account_master_id`, `idx_ledger_account_active`.

### 2. `nominees`
Stores nominee master records (`Master --> Nominee`).
- Columns: `id`, `name` (`NOT NULL`), `age`, `father_husband`, `mobile`, `address` (`NOT NULL`), `photo_path`, `doc1_path`, `remarks`, `created_at`, `updated_at`.
- Indexes: `idx_nominees_name`, `idx_nominees_mobile`.

### 3. `customers`
Stores customer master records (`Master --> Customer`).
- Columns: `id`, `customer_id` (`VARCHAR(30) NOT NULL UNIQUE`), `name` (`NOT NULL`), `date_of_birth` (`DATE`), `age`, `father_husband`, `mobile_1`, `mobile_2`, `temp_address`, `permanent_address` (`NOT NULL`), `photo_path`, `doc1_path`, `doc2_path`, `doc3_path`, `nominee_id` (`REFERENCES nominees(id) ON DELETE RESTRICT`), `remarks`, `created_at`, `updated_at`.
- Indexes: `idx_customers_name`, `idx_customers_mobile_1`, `idx_customers_mobile_2`, `idx_customers_nominee_id`.

### 4. `plans`
Stores loan plan master records (`Master --> Plans`).
- Columns: `id`, `name` (`VARCHAR(100) NOT NULL UNIQUE`), `roi` (`NUMERIC(18,4)`), `duration` (`INTEGER`), `created_at`, `updated_at`.
- Seeded rows: `('Daily', 0.0200, 100)` and `('Weekly', NULL, 10)`.

### 5. `ledgers`
Stores ledger master records (`Master --> Ledger`).
- Columns: `id`, `ledger_name` (`VARCHAR(150) NOT NULL UNIQUE`), `ledger_group_id` (`REFERENCES ledger_group(id) ON DELETE RESTRICT`), `opening_balance` (`NUMERIC(18,2) NOT NULL DEFAULT 0.00`), `ledger_date` (`DATE`), `created_at`, `updated_at`.
- Indexes: `idx_ledgers_ledger_name`, `idx_ledgers_ledger_group_id`.

### 6. `loans`
Stores issued loans (`Entry --> Loans`).
- Columns: `id`, `loan_no` (`VARCHAR(30) NOT NULL UNIQUE`), `customer_id` (`REFERENCES customers(id) ON DELETE RESTRICT`), `plan_id` (`REFERENCES plans(id) ON DELETE RESTRICT`), `plan_name`, `loan_date` (`DATE NOT NULL`), `first_due_date` (`DATE NOT NULL`), `loan_amount` (`NUMERIC(18,2)`), `deduction` (`NUMERIC(18,2)`), `doc_charges` (`NUMERIC(18,2)`), `cash_handover` (`NUMERIC(18,2)`), `duration` (`INTEGER`), `installment_amount` (`NUMERIC(18,2)`), `handover_mode` (`'CASH' | 'GPAY' | 'BOTH'`), `handover_cash_amount` (`NUMERIC(18,2)`), `handover_gpay_amount` (`NUMERIC(18,2)`), `status` (`'ACTIVE' | 'CLOSED'`), `created_at`, `updated_at`.
- Indexes: `idx_loans_customer_id`, `idx_loans_plan_id`, `idx_loans_loan_date`, `idx_loans_status`.

### 7. `loan_installments`
Stores the installment due-date schedule generated on loan creation.
- Columns: `id`, `loan_id` (`REFERENCES loans(id) ON DELETE CASCADE`), `installment_no`, `due_date` (`DATE`), `due_amount` (`NUMERIC(18,2)`), `paid_amount` (`NUMERIC(18,2)`), `late_fee_paid` (`NUMERIC(18,2)`), `status` (`'PENDING' | 'PARTIAL' | 'PAID'`), `paid_date` (`DATE`), `created_at`, `updated_at`.
- Unique constraint: `uq_loan_installment (loan_id, installment_no)`.
- Indexes: `idx_loan_installments_loan_id`, `idx_loan_installments_due_date`, `idx_loan_installments_status`.

### 8. `receipts`
Stores payment receipts and immutable reprint snapshots (`Entry --> Receipts`).
- Core columns: `id`, `receipt_no` (`VARCHAR(30) NOT NULL UNIQUE`), `loan_id` (`REFERENCES loans(id) ON DELETE RESTRICT`), `customer_id` (`REFERENCES customers(id) ON DELETE RESTRICT`), `payment_date` (`DATE`), `payment_mode` (`'CASH' | 'GPAY' | 'BOTH'`), `cash_amount` (`NUMERIC(18,2)`), `gpay_amount` (`NUMERIC(18,2)`), `installment_paid_amount` (`NUMERIC(18,2)`), `late_fee` (`NUMERIC(18,2)`), `total_amount` (`NUMERIC(18,2)`).
- Snapshot columns preserved for historical reprinting: `receipt_customer_id`, `receipt_customer_name`, `receipt_customer_mobile`, `receipt_customer_address`, `receipt_loan_no`, `receipt_plan_name`, `receipt_loan_amount`, `previous_paid_amount`, `balance_after_payment`, `remarks`, `created_at`, `updated_at`.
- Indexes: `idx_receipts_loan_id`, `idx_receipts_customer_id`, `idx_receipts_payment_date`.

### 9. `receipt_installment_allocations`
Links each receipt to the installment rows it paid down.
- Columns: `id`, `receipt_id` (`REFERENCES receipts(id) ON DELETE CASCADE`), `installment_id` (`REFERENCES loan_installments(id) ON DELETE RESTRICT`), `allocated_amount` (`NUMERIC(18,2)`).
- Indexes: `idx_receipt_alloc_receipt_id`, `idx_receipt_alloc_installment_id`.
