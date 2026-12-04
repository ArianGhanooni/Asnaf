import axios from 'axios';

const PERSIAN_DIGITS = '۰۱۲۳۴۵۶۷۸۹';
const ARABIC_DIGITS = '٠١٢٣٤٥٦٧٨٩';

/**
 * Converts all Persian and Arabic digits in the string to ASCII digits (0-9).
 */
export function normalizeDigits(value: string): string {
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

/**
 * Normalizes Arabic Yeh/Kaf characters to standard Persian forms and trims outer whitespace.
 */
export function cleanPersianText(value: string): string {
  if (!value) return '';
  return value
    .replace(/\u064A/g, '\u06CC')
    .replace(/\u0649/g, '\u06CC')
    .replace(/\u0643/g, '\u06A9')
    .replace(/\u06C0/g, '\u0647')
    .trim();
}

/**
 * Normalizes an Iranian mobile number into canonical 09xxxxxxxxx format.
 */
export function normalizeIranianMobile(mobile: string): string {
  if (!mobile) return '';
  let digits = normalizeDigits(mobile).replace(/[^\d]/g, '');
  if (digits.startsWith('0098') && digits.length === 14) {
    digits = `0${digits.slice(4)}`;
  } else if (digits.startsWith('98') && digits.length === 12) {
    digits = `0${digits.slice(2)}`;
  } else if (digits.startsWith('9') && digits.length === 10) {
    digits = `0${digits}`;
  }
  return digits;
}

/**
 * Checks whether the input is a valid 11-digit Iranian mobile number (09xxxxxxxxx).
 */
export function isValidIranianMobile(mobile: string): boolean {
  const normalized = normalizeIranianMobile(mobile);
  return /^09\d{9}$/.test(normalized);
}

/**
 * Normalizes Iranian landline or mobile phone numbers (e.g. 061-32214510 -> 06132214510).
 */
export function normalizeIranianPhone(phone: string): string {
  return normalizeIranianMobile(phone);
}

/**
 * Validates Iranian 11-digit landline (0[1-9]xxxxxxxxx) or mobile number.
 */
export function isValidIranianPhone(phone: string): boolean {
  const normalized = normalizeIranianPhone(phone);
  return /^0[1-9]\d{9}$/.test(normalized);
}

/**
 * Validates official Iranian 10-digit National Code (کد ملی) checksum.
 */
export function isValidIranianNationalCode(nationalCode: string): boolean {
  if (!nationalCode) return false;
  let normalized = normalizeDigits(nationalCode).trim();
  if (normalized.length < 8 || normalized.length > 10 || !/^\d+$/.test(normalized)) {
    return false;
  }
  if (normalized.length < 10) {
    normalized = normalized.padStart(10, '0');
  }
  if (/^(\d)\1{9}$/.test(normalized)) {
    return false;
  }

  let sum = 0;
  for (let i = 0; i < 9; i++) {
    sum += Number(normalized[i]) * (10 - i);
  }
  const remainder = sum % 11;
  const checkDigit = Number(normalized[9]);

  return remainder < 2 ? checkDigit === remainder : checkDigit === 11 - remainder;
}

/**
 * Normalizes a username to lowercase ASCII trimmed format.
 */
export function normalizeUsername(username: string): string {
  if (!username) return '';
  return normalizeDigits(username).trim().toLowerCase();
}

/**
 * Validates username (3-50 chars: lowercase/uppercase ASCII letters, digits, ., _, -).
 */
export function isValidUsername(username: string): boolean {
  const normalized = normalizeUsername(username);
  return /^[a-z0-9._-]{3,50}$/.test(normalized);
}

export type ValidationRule = (val: string) => boolean | string;

export function requiredRule(fieldLabel = 'این فیلد'): ValidationRule {
  return (val: string) => (Boolean(val && val.trim().length > 0) ? true : `${fieldLabel} الزامی است.`);
}

export function minLengthRule(min: number, fieldLabel = 'این فیلد'): ValidationRule {
  return (val: string) =>
    !val || val.trim().length >= min ? true : `${fieldLabel} باید حداقل ${min} کاراکتر باشد.`;
}

export function nationalCodeRule(): ValidationRule {
  return (val: string) =>
    isValidIranianNationalCode(val) ? true : 'کد ملی واردشده ۱۰ رقمی معتبر نیست.';
}

export function mobileRule(): ValidationRule {
  return (val: string) =>
    isValidIranianMobile(val) ? true : 'شماره همراه باید ۱۱ رقمی معتبر و با 09 شروع شود.';
}

export function phoneRule(): ValidationRule {
  return (val: string) =>
    isValidIranianPhone(val) ? true : 'شماره تماس باید ۱۱ رقمی معتبر (مانند 06132214510 یا 0916...) باشد.';
}

export function usernameRule(): ValidationRule {
  return (val: string) =>
    isValidUsername(val)
      ? true
      : 'نام کاربری باید بین ۳ تا ۵۰ کاراکتر انگلیسی (حروف، اعداد، نقطه، خط تیره یا زیرخط) باشد.';
}

/**
 * Extracts human-readable Persian API error messages from Axios ProblemDetails, validation errors, or fallback Error.
 */
export function extractApiErrorMessage(err: unknown, fallback: string): string {
  if (axios.isAxiosError(err)) {
    const data = err.response?.data as
      | {
          detail?: string;
          title?: string;
          message?: string;
          errors?: Record<string, string[] | string>;
        }
      | string
      | undefined;
    if (typeof data === 'string' && data.trim()) return data;
    if (data && typeof data === 'object') {
      if (data.errors && typeof data.errors === 'object') {
        const errorList = Object.values(data.errors)
          .flat()
          .filter((msg): msg is string => typeof msg === 'string' && !!msg.trim());
        if (errorList.length > 0) {
          return errorList.join(' | ');
        }
      }
      if (typeof data.detail === 'string' && data.detail.trim()) return data.detail;
      if (typeof data.message === 'string' && data.message.trim()) return data.message;
      if (typeof data.title === 'string' && data.title.trim()) return data.title;
    }
  }
  return err instanceof Error ? err.message : fallback;
}

