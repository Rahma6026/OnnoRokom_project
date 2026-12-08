const DHAKA_TZ = 'Asia/Dhaka';

export function formatBdt(amount: number): string {
  return `${Math.trunc(amount).toLocaleString('en-US')} BDT`;
}

export function formatDhakaDateTime(isoString: string): string {
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return isoString;

  return new Intl.DateTimeFormat('en-GB', {
    timeZone: DHAKA_TZ,
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: true,
  }).format(date);
}

export function formatDhakaDate(isoString: string): string {
  const date = new Date(isoString);
  if (Number.isNaN(date.getTime())) return isoString;

  return new Intl.DateTimeFormat('en-GB', {
    timeZone: DHAKA_TZ,
    year: 'numeric',
    month: 'short',
    day: '2-digit',
  }).format(date);
}

export function getTodayDhakaInputValue(): string {
  // Returns YYYY-MM-DD in Asia/Dhaka regardless of cashier's browser timezone
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: DHAKA_TZ,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date());

  const year = parts.find((p) => p.type === 'year')?.value ?? '2026';
  const month = parts.find((p) => p.type === 'month')?.value ?? '01';
  const day = parts.find((p) => p.type === 'day')?.value ?? '01';
  return `${year}-${month}-${day}`;
}

/**
 * Mirrors backend MidpointRounding.AwayFromZero integer BDT math for live admission preview.
 */
export function calculateAdmissionPreview(
  courses: Array<{ id: number; name: string; currentFee: number }>,
  discountPercentage: number
) {
  const safePct = Number.isFinite(discountPercentage)
    ? Math.max(0, Math.min(100, Math.round(discountPercentage * 100) / 100))
    : 0;

  const totalFee = courses.reduce((sum, c) => sum + Math.trunc(c.currentFee), 0);

  // Integer-safe multiplication (pct scaled by 100 to avoid float midpoint errors like 87.5)
  const pctTimes100 = Math.round(safePct * 100);
  const numerator = totalFee * pctTimes100;
  const remainder = numerator % 10000;
  let totalDiscount = Math.floor(numerator / 10000);
  if (remainder >= 5000) {
    totalDiscount += 1;
  }

  const totalPayable = totalFee - totalDiscount;

  return {
    totalFee,
    discountPercentage: safePct,
    totalDiscount,
    totalPayable,
  };
}

export function createIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `${Date.now()}-${Math.random().toString(36).slice(2, 12)}`;
}
