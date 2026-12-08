-- Post-load-test PostgreSQL Integrity Audit Queries
-- Run against the database after executing load-tests/admission-season.js

-- 1. Verify zero duplicate 10-digit receipt numbers
SELECT receipt_number, COUNT(*) AS occurrences
FROM payments
GROUP BY receipt_number
HAVING COUNT(*) > 1;

-- 2. Verify zero skipped receipt numbers per branch (MAX sequence == COUNT of payments per branch)
SELECT b.id AS branch_id,
       b.code,
       b.name,
       s.last_sequence,
       COUNT(p.id) AS total_payments,
       (s.last_sequence - COUNT(p.id)) AS gap_count
FROM branches b
JOIN branch_receipt_sequences s ON s.branch_id = b.id
LEFT JOIN payments p ON p.branch_id = b.id
GROUP BY b.id, b.code, b.name, s.last_sequence;

-- 3. Verify zero overpayments / zero negative student dues
SELECT a.id AS admission_id,
       a.student_id,
       a.total_payable,
       COALESCE(SUM(p.amount) FILTER (WHERE r.id IS NULL), 0) AS net_paid,
       (a.total_payable - COALESCE(SUM(p.amount) FILTER (WHERE r.id IS NULL), 0)) AS outstanding_due
FROM admissions a
LEFT JOIN payments p ON p.admission_id = a.id
LEFT JOIN payment_reversals r ON r.payment_id = p.id
GROUP BY a.id, a.student_id, a.total_payable
HAVING (a.total_payable - COALESCE(SUM(p.amount) FILTER (WHERE r.id IS NULL), 0)) < 0;

-- 4. Verify zero duplicate reversals for any payment
SELECT payment_id, COUNT(*) AS reversal_count
FROM payment_reversals
GROUP BY payment_id
HAVING COUNT(*) > 1;
