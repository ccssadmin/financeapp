# Modules & Business Rules

This project implements the six modules in the exact left-navigation order specified by the requirements:

1. **Customer**
2. **Nominee**
3. **Plans**
4. **Ledger**
5. **Loans**
6. **Receipts**

---

## 1. Customer (`Master --> Customer`)

**View / ViewModel / Service:** `CustomerView.xaml`, `CustomerViewModel`, `CustomerService`

| Field | Entry | Control | Validation / Behavior |
|---|---|---|---|
| `Customer ID` | Automatic | Read-only TextBox | Auto-generated alphanumeric (`CUS01`, `CUS02`, ..., `CUS100`) via `CustomerIdFormatter.FormatNext` |
| `Name` | Manual | TextBox | Mandatory |
| `Date of Birth` | Manual | DatePicker (Short Calendar) | Optional (`DATE` in PostgreSQL) |
| `Age` | Manual | TextBox | Optional (`0`–`150` if entered) |
| `Father / Husband` | Manual | TextBox | Optional |
| `Mobile 1` | Manual | TextBox | Optional |
| `Mobile 2` | Manual | TextBox | Optional |
| `Temp Address` | Manual | TextBox | Optional |
| `Permanent Address` | Manual | TextBox | Mandatory |
| `Photo` | Manual | Camera Capture + Browse | Optional; displays attached thumbnail & preview |
| `Doc 1`, `Doc 2`, `Doc 3` | Manual | Browse + View + Clear | Optional; viewable via preview dialog or external viewer |
| `Nominee` | Manual | Picker Button (`NomineePickerWindow`) | Mandatory; selects from `nominees` master |
| `Remarks` | Manual | TextBox | Optional |

**Capabilities:**
- Full CRUD (`New`, `Save`, `Delete`).
- Tokenized search (`SqlSearchHelper.BuildTokenFilter`) across `customer_id`, `name`, `mobile_1`, `mobile_2`, `temp_address`, and `permanent_address` (matches any word in addresses).
- Label displaying total person count (`Total Persons: N`).

---

## 2. Nominee (`Master --> Nominee`)

**View / ViewModel / Service:** `NomineeView.xaml`, `NomineeViewModel`, `NomineeService`

| Field | Entry | Control | Validation / Behavior |
|---|---|---|---|
| `Name` | Manual | TextBox | Mandatory |
| `Age` | Manual | TextBox | Optional (`0`–`150` if entered) |
| `Father / Husband` | Manual | TextBox | Optional |
| `Mobile` | Manual | TextBox | Optional |
| `Address` | Manual | TextBox | Mandatory |
| `Photo` | Manual | Camera Capture + Browse | Optional; live preview |
| `Doc 1` | Manual | Browse + View + Clear | Optional; viewable |
| `Remarks` | Manual | TextBox | Optional |

**Capabilities:**
- Full CRUD (`New`, `Save`, `Delete`). Deleting a nominee linked to an existing customer is blocked by `ON DELETE RESTRICT` and mapped to a validation error.
- Search across `name`, `mobile`, and any word in `address`.

---

## 3. Plans (`Master --> Plans`)

**View / ViewModel / Service:** `PlansView.xaml`, `PlansViewModel`, `PlanService`

| Field | Entry | Control | Validation / Behavior |
|---|---|---|---|
| `Name` | Manual | TextBox | Mandatory, unique |
| `ROI` | Manual | TextBox | Optional (`>= 0` if entered) |
| `Duration` | Manual | TextBox | Optional (`> 0` if entered) |

**Seeded Plans (`03_seed.sql`):**
- `Daily`: `ROI = 0.0200`, `Duration = 100`
- `Weekly`: `ROI = NULL`, `Duration = 10`

---

## 4. Ledger Account (`Master --> Ledger`)

**View / ViewModel / Service:** `LedgerView.xaml`, `LedgerViewModel`, `LedgerAccountService`

| Field | Entry | Control | Validation / Behavior |
|---|---|---|---|
| `Account Name` | Manual | TextBox | Mandatory, unique (e.g., `CASH`, `GPAY`) |
| `Ledger Group` | Dropdown Selection | ComboBox | Loaded from active `ledger_group` rows; filters `Ledger Master` |
| `Ledger Master` | Dropdown Selection | ComboBox | Mandatory; dynamically filtered by selected `Ledger Group` from `ledger_master`; saves `ledger_master_id` |
| `Opening Balance` | Manual | TextBox | Numeric input validated to 2 decimal places (`NUMERIC(18,2)`) |
| `Opening Date` | Manual | DatePicker (Short Calendar) | Optional (`DATE`) |
| `Active Status` | Manual | CheckBox | `BOOLEAN` (default `TRUE`) |

**Capabilities:**
- Full CRUD (`New`, `Save`, `Delete`) for Ledger Account only (no WPF CRUD screens for `Ledger Group` or `Ledger Master`).
- Search across `account_name`, `master_name`, and `group_name`; listing displays both `Ledger Group` and `Ledger Master`.
- All dropdown values come strictly from PostgreSQL (`LedgerGroupRepository.GetActiveGroupsAsync`, `LedgerMasterRepository.GetActiveByGroupIdAsync`).

---

## 5. Loans (`Entry --> Loans`)

**View / ViewModel / Service:** `LoansView.xaml`, `LoansViewModel`, `LoanService`, `LoanDomainCalculator`

### Excel Plan Defaults & Calculations

- **Daily Plan Example:**
  - `Loan Amount`: `10,000.00`
  - `Deduction`: `1,000.00`
  - `Doc Charges`: `50.00`
  - `Cash Handover`: `8,950.00`
  - `Duration`: `100`
  - `Installment Rs`: `100.00`
- **Weekly Plan Example:**
  - `Loan Amount`: `10,000.00`
  - `Deduction`: `1,000.00`
  - `Doc Charges`: `100.00`
  - `Cash Handover`: `8,900.00`
  - `Duration`: `10`
  - `Installment Rs`: `1,000.00`
- **Cash Handover Formula:**
  `Cash Handover = Loan Amount - (Deduction + Doc Charges)`

### Due-Date Rules

- **Daily:** First due date is `Loan Date + 1 day`, and subsequent installments fall every `1` day.
- **Weekly:** First due date is the 8th day inclusive from `Loan Date` (`Loan Date + 7 days`; e.g., `24/11/2026` → `01/12/2026`), and subsequent installments fall every `7` days.
- **Handover Mode:** `CASH`, `GPAY`, or `BOTH` (when `BOTH`, `Handover CASH + Handover GPAY` must equal `Cash Handover`).

Loan creation inserts the `loans` record and all `loan_installments` rows atomically inside a PostgreSQL transaction.

---

## 6. Receipts (`Entry --> Receipts`)

**View / ViewModel / Service:** `ReceiptsView.xaml`, `ReceiptsViewModel`, `ReceiptService`, `ReceiptRepository`

1. **Search:** Filters customers by `Customer Name`, `Loan No`, or `Mobile No` (`mobile_1` / `mobile_2`). Searching by `Loan No` automatically selects the matching customer and loan.
2. **Customer Details:** Displays customer photo, ID, name, mobile numbers, nominee, permanent/temp addresses, and all loans for the customer.
3. **Loan Summary & History:** Selecting a loan displays `Loan Amount`, `Total Paid`, `Pending Amount`, `Late Fee Paid`, `Next Due Date`, overdue notification (when `NextDueDate < PaymentDate`), payment history (`receipts`), and installment schedule (`loan_installments`).
4. **Payment Modes:** Supports `CASH`, `GPAY`, or `BOTH`, plus an optional manual `Late Fee` (`0.00` default).
5. **Transactional Recording & Immediate Print:** `ReceiptRepository.CreatePaymentReceiptTransactionAsync` locks the loan and installment rows (`FOR UPDATE`), verifies `InstallmentPaidAmount <= PendingBefore`, generates `REC0001`-style `receipt_no`, inserts the receipt, allocates paid amounts sequentially across pending installments, closes the loan when pending balance reaches `0.00`, and opens `ReceiptPrintPreviewWindow`.
6. **Historical Reprinting:** Every receipt stores immutable snapshot fields (`receipt_customer_*`, `receipt_loan_*`, `previous_paid_amount`, `balance_after_payment`). Both the loan's Payment History panel and the **Historical Receipts (Reprint)** tab allow reprinting any past receipt with its original details preserved.
