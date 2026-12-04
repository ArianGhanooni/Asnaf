/**
 * Jalali (Shamsi) <-> Gregorian (Miladi) date utilities.
 */

const PERSIAN_DIGITS = '۰۱۲۳۴۵۶۷۸۹';
const ARABIC_DIGITS = '٠١٢٣٤٥٦٧٨٩';

export function normalizePersianDigits(value: string): string {
  if (!value) return '';
  let result = '';
  for (const ch of value) {
    const pIdx = PERSIAN_DIGITS.indexOf(ch);
    if (pIdx !== -1) {
      result += String(pIdx);
      continue;
    }
    const aIdx = ARABIC_DIGITS.indexOf(ch);
    if (aIdx !== -1) {
      result += String(aIdx);
      continue;
    }
    result += ch;
  }
  return result;
}

export function jalaliToGregorian(
  jy: number,
  jm: number,
  jd: number,
): { gy: number; gm: number; gd: number } {
  const gy = jy <= 979 ? 621 : 1600;
  let jy2 = jy <= 979 ? jy : jy - 979;

  let days =
    365 * jy2 +
    Math.floor(jy2 / 33) * 8 +
    Math.floor(((jy2 % 33) + 3) / 4) +
    78 +
    jd +
    (jm < 7 ? (jm - 1) * 31 : (jm - 7) * 30 + 186);

  let g_y = gy + 400 * Math.floor(days / 146097);
  days %= 146097;

  if (days >= 36525) {
    days--;
    g_y += 100 * Math.floor(days / 36524);
    days %= 36524;
    if (days >= 365) days++;
  }

  g_y += 4 * Math.floor(days / 1461);
  days %= 1461;

  if (days >= 366) {
    days--;
    g_y += Math.floor(days / 365);
    days %= 365;
  }

  const sal_a = [
    0,
    31,
    (g_y % 4 === 0 && g_y % 100 !== 0) || g_y % 400 === 0 ? 29 : 28,
    31,
    30,
    31,
    30,
    31,
    31,
    30,
    31,
    30,
    31,
  ];
  let gm = 0;
  while (gm < 12) {
    const nextMonthDays = sal_a[gm + 1] ?? 0;
    if (days < nextMonthDays) break;
    days -= nextMonthDays;
    gm++;
  }

  return { gy: g_y, gm: gm + 1, gd: days + 1 };
}

export function gregorianToJalali(
  gy: number,
  gm: number,
  gd: number,
): { jy: number; jm: number; jd: number } {
  const g_d_m = [
    0,
    31,
    (gy % 4 === 0 && gy % 100 !== 0) || gy % 400 === 0 ? 29 : 28,
    31,
    30,
    31,
    30,
    31,
    31,
    30,
    31,
    30,
    31,
  ];
  const gy2 = gm > 2 ? gy + 1 : gy;
  let days =
    355666 +
    365 * gy +
    Math.floor((gy2 + 3) / 4) -
    Math.floor((gy2 + 99) / 100) +
    Math.floor((gy2 + 399) / 400) +
    gd;
  for (let i = 0; i < gm; ++i) {
    days += g_d_m[i] ?? 0;
  }
  let jy = -1595 + 33 * Math.floor(days / 12053);
  days %= 12053;
  jy += 4 * Math.floor(days / 1461);
  days %= 1461;
  if (days > 365) {
    jy += Math.floor((days - 1) / 365);
    days = (days - 1) % 365;
  }
  const jm = days < 186 ? 1 + Math.floor(days / 31) : 7 + Math.floor((days - 186) / 30);
  const jd = 1 + (days < 186 ? days % 31 : (days - 186) % 30);
  return { jy, jm, jd };
}

/**
 * Parses a Shamsi date string (e.g. "1365/04/15" or "۱۳۶۵/۰۴/۱۵") into an ISO 8601 UTC date string ("1986-07-06T00:00:00.000Z")
 */
export function parseJalaliToIso(persianDate: string | null | undefined): string | null {
  if (!persianDate) return null;
  const normalized = normalizePersianDigits(persianDate.trim());
  const parts = normalized.split(/[/.-]/).map((p) => parseInt(p, 10));
  if (parts.length !== 3 || parts.some(isNaN)) return null;
  const [jy, jm, jd] = parts;
  if (!jy || !jm || !jd || jy < 1300 || jy > 1500 || jm < 1 || jm > 12 || jd < 1 || jd > 31) {
    return null;
  }
  const { gy, gm, gd } = jalaliToGregorian(jy, jm, jd);
  const mm = String(gm).padStart(2, '0');
  const dd = String(gd).padStart(2, '0');
  return `${gy}-${mm}-${dd}T00:00:00.000Z`;
}

/**
 * Formats a Gregorian date or ISO string into a standard Shamsi string ("YYYY/MM/DD")
 */
export function formatGregorianToJalali(dateInput: Date | string | null | undefined): string {
  if (!dateInput) return '';
  const date = typeof dateInput === 'string' ? new Date(dateInput) : dateInput;
  if (isNaN(date.getTime())) return '';
  const { jy, jm, jd } = gregorianToJalali(date.getFullYear(), date.getMonth() + 1, date.getDate());
  const mm = String(jm).padStart(2, '0');
  const dd = String(jd).padStart(2, '0');
  return `${jy}/${mm}/${dd}`;
}
