import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter } from 'k6/metrics';

const BASE_URL = __ENV.API_BASE_URL || 'http://localhost:8080';

const paymentsCreated = new Counter('payments_created');
const overpaymentsRejected = new Counter('overpayments_rejected_422');
const reversalsCreated = new Counter('reversals_created_201');
const reversalsRejected = new Counter('reversals_rejected_409');

export const options = {
  scenarios: {
    same_student_contention: {
      executor: 'per-vu-iterations',
      exec: 'contendSameStudent',
      vus: 15,
      iterations: 2,
      startTime: '0s',
    },
    concurrent_reversal_storm: {
      executor: 'per-vu-iterations',
      exec: 'stormReversal',
      vus: 10,
      iterations: 1,
      startTime: '1s',
    },
    multi_branch_payments: {
      executor: 'constant-vus',
      exec: 'payAcrossBranches',
      vus: 10,
      duration: '15s',
      startTime: '2s',
    },
    high_volume_reads: {
      executor: 'constant-vus',
      exec: 'readCatalogAndLists',
      vus: 15,
      duration: '15s',
      startTime: '2s',
    },
  },
  thresholds: {
    http_req_duration: ['p(95)<1500'],
  },
};

function jsonHeaders(extra = {}) {
  return {
    headers: Object.assign({ 'Content-Type': 'application/json' }, extra),
  };
}

function getDhakaToday() {
  const now = new Date();
  const dhakaMs = now.getTime() + 6 * 60 * 60 * 1000;
  return new Date(dhakaMs).toISOString().slice(0, 10);
}

export function setup() {
  const suffix = Date.now();

  const b1Res = http.post(
    `${BASE_URL}/branches`,
    JSON.stringify({ name: `Load Dhaka ${suffix}`, address: 'Dhaka' }),
    jsonHeaders()
  );
  check(b1Res, { 'setup branch 1 created': (r) => r.status === 201 });
  const branch1 = b1Res.json();

  const b2Res = http.post(
    `${BASE_URL}/branches`,
    JSON.stringify({ name: `Load Chattogram ${suffix}`, address: 'Chattogram' }),
    jsonHeaders()
  );
  check(b2Res, { 'setup branch 2 created': (r) => r.status === 201 });
  const branch2 = b2Res.json();

  const progRes = http.post(
    `${BASE_URL}/programs`,
    JSON.stringify({
      name: `Load Engineering ${suffix}`,
      description: 'Admission season load test batch',
      courses: [
        { name: 'Frontend', currentFee: 8000 },
        { name: 'Backend', currentFee: 12000 },
        { name: 'Database', currentFee: 5000 },
      ],
    }),
    jsonHeaders()
  );
  check(progRes, { 'setup program created': (r) => r.status === 201 });
  const program = progRes.json();
  const courseIds = program.courses.map((c) => c.id);

  // Create hot contention student (25,000 BDT due)
  const hotRes = http.post(
    `${BASE_URL}/students`,
    JSON.stringify({
      name: `Hot Contention Student ${suffix}`,
      mobile: '01700000001',
      branchId: branch1.id,
      programId: program.id,
      courseIds,
      discountPercentage: 0,
    }),
    jsonHeaders()
  );
  check(hotRes, { 'hot student created': (r) => r.status === 201 });
  const hotStudent = hotRes.json();

  // Create student & payment specifically for reversal storm
  const revStudentRes = http.post(
    `${BASE_URL}/students`,
    JSON.stringify({
      name: `Reversal Storm Student ${suffix}`,
      mobile: '01700000002',
      branchId: branch2.id,
      programId: program.id,
      courseIds,
      discountPercentage: 0,
    }),
    jsonHeaders()
  );
  const revStudent = revStudentRes.json();

  const revPayRes = http.post(
    `${BASE_URL}/students/${revStudent.studentId}/payments`,
    JSON.stringify({ branchId: branch2.id, amount: 5000, note: 'Target for reversal storm' }),
    jsonHeaders({ 'Idempotency-Key': `setup-rev-${suffix}` })
  );
  check(revPayRes, { 'reversal target payment created': (r) => r.status === 201 });
  const targetPayment = revPayRes.json();

  // Pool of 20 students across both branches
  const studentIds = [];
  for (let i = 0; i < 20; i++) {
    const bId = i % 2 === 0 ? branch1.id : branch2.id;
    const sRes = http.post(
      `${BASE_URL}/students`,
      JSON.stringify({
        name: `Load Student ${i} ${suffix}`,
        mobile: `018${String(10000000 + i)}`,
        branchId: bId,
        programId: program.id,
        courseIds,
        discountPercentage: 10, // 22,500 BDT payable each
      }),
      jsonHeaders()
    );
    if (sRes.status === 201) {
      studentIds.push(sRes.json().studentId);
    }
  }

  return {
    branchIds: [branch1.id, branch2.id],
    programId: program.id,
    hotStudentId: hotStudent.studentId,
    reversalTargetPaymentId: targetPayment.paymentId,
    studentIds,
    today: getDhakaToday(),
  };
}

export function contendSameStudent(data) {
  const branchId = data.branchIds[__VU % data.branchIds.length];
  const key = `hot-${__VU}-${__ITER}-${Date.now()}`;
  const res = http.post(
    `${BASE_URL}/students/${data.hotStudentId}/payments`,
    JSON.stringify({ branchId, amount: 5000, note: `Contention VU ${__VU}` }),
    jsonHeaders({ 'Idempotency-Key': key })
  );

  check(res, {
    'hot student payment is 201 or 422': (r) => r.status === 201 || r.status === 422,
  });

  if (res.status === 201) paymentsCreated.add(1);
  if (res.status === 422) overpaymentsRejected.add(1);
}

export function stormReversal(data) {
  const key = `rev-storm-${__VU}-${__ITER}`;
  const res = http.post(
    `${BASE_URL}/payments/${data.reversalTargetPaymentId}/reversal`,
    JSON.stringify({ reason: `Concurrent reversal test VU ${__VU}` }),
    jsonHeaders({ 'Idempotency-Key': key })
  );

  check(res, {
    'reversal storm is 201 or 409': (r) => r.status === 201 || r.status === 409,
  });

  if (res.status === 201) reversalsCreated.add(1);
  if (res.status === 409) reversalsRejected.add(1);
}

export function payAcrossBranches(data) {
  const studentId = data.studentIds[Math.floor(Math.random() * data.studentIds.length)];
  const branchId = data.branchIds[Math.floor(Math.random() * data.branchIds.length)];
  const amount = Math.random() < 0.15 ? 30000 : 1000; // 15% intentional excess to test zero skipped receipts
  const key = `pool-${__VU}-${__ITER}-${Math.random()}`;

  const res = http.post(
    `${BASE_URL}/students/${studentId}/payments`,
    JSON.stringify({ branchId, amount, note: `Pool VU ${__VU}` }),
    jsonHeaders({ 'Idempotency-Key': key })
  );

  check(res, {
    'pool payment is 201 or 422': (r) => r.status === 201 || r.status === 422,
  });

  if (res.status === 201) paymentsCreated.add(1);
  if (res.status === 422) overpaymentsRejected.add(1);
  sleep(0.05);
}

export function readCatalogAndLists(data) {
  const r1 = http.get(`${BASE_URL}/programs`);
  check(r1, { 'GET /programs 200': (r) => r.status === 200 });

  const r2 = http.get(`${BASE_URL}/students?page=1&pageSize=20`);
  check(r2, { 'GET /students 200': (r) => r.status === 200 });

  const bId = data.branchIds[__VU % data.branchIds.length];
  const r3 = http.get(`${BASE_URL}/branches/${bId}/collections?date=${data.today}`);
  check(r3, { 'GET /collections 200': (r) => r.status === 200 });

  const r4 = http.get(`${BASE_URL}/branches/${bId}/dues`);
  check(r4, { 'GET /dues 200': (r) => r.status === 200 });

  sleep(0.05);
}

export function teardown(data) {
  // 1. Verify hot contention student never overpaid or went negative
  const hotRes = http.get(`${BASE_URL}/students/${data.hotStudentId}`);
  const hot = hotRes.json();
  check(hotRes, {
    'hot student due >= 0': () => hot.outstandingDue >= 0,
    'hot student netPaid <= totalPayable': () => hot.netPaid <= hot.totalPayable,
  });

  // 2. Verify sequential gap-free receipts & report reconciliation per branch
  for (const bId of data.branchIds) {
    const colRes = http.get(`${BASE_URL}/branches/${bId}/collections?date=${data.today}`);
    const col = colRes.json();
    const receipts = col.payments.map((p) => p.receiptNumber).sort();
    const uniqueReceipts = new Set(receipts);

    let sequential = true;
    for (let i = 0; i < receipts.length; i++) {
      const seq = Number(receipts[i].slice(3));
      if (seq !== i + 1) {
        sequential = false;
        break;
      }
    }

    check(colRes, {
      [`branch ${bId} zero duplicate receipts`]: () => uniqueReceipts.size === receipts.length,
      [`branch ${bId} zero skipped receipt numbers`]: () => sequential,
      [`branch ${bId} net collection matches`]: () =>
        col.netCollection === col.totalCollected - col.totalReversed,
    });
  }
}
