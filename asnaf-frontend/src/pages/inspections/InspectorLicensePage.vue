<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useQuasar } from 'quasar';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import { statusLabels, type Unit } from 'src/types/asnaf';
import { fa } from 'src/utils/fa';
import {
  FileCheck,
  Search,
  Upload,
  Download,
  CheckCircle2,
  Building2,
  User,
  Phone,
  MapPin,
  X,
  Info,
} from 'lucide-vue-next';

const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

const searchQuery = ref('');
const filterMode = ref<'all' | 'pending' | 'licensed'>('all');

const showLicenseModal = ref(false);
const activeUnit = ref<Unit | null>(null);
const licenseNumberInput = ref('');
const licenseFileDataUrl = ref('');
const licenseFileName = ref('');
const licenseNotesInput = ref('');
const savingLicense = ref(false);

onMounted(() => {
  if (unitsStore.units.length === 0 && !unitsStore.loadingUnits) {
    void unitsStore.fetchUnits();
  }
});

const roleScopedUnits = computed<Unit[]>(() => {
  const role = sessionStore.session?.role;
  const userOrg = sessionStore.session?.org || '';
  return unitsStore.units.filter((u) => {
    if (role === 'union' && userOrg) {
      return u.union.includes(userOrg) || userOrg.includes(u.union);
    }
    return true;
  });
});

const filteredUnits = computed<Unit[]>(() => {
  let list = roleScopedUnits.value;
  if (filterMode.value === 'licensed') {
    list = list.filter((u) => u.status === 'licensed' || u.hasLicense || Boolean(u.licenseFileUrl));
  } else if (filterMode.value === 'pending') {
    list = list.filter((u) => u.status !== 'licensed' && !u.hasLicense);
  }
  const q = searchQuery.value.trim().toLowerCase();
  if (!q) return list;
  return list.filter(
    (u) =>
      u.name.toLowerCase().includes(q) ||
      u.operator.toLowerCase().includes(q) ||
      u.nationalId.includes(q) ||
      u.union.toLowerCase().includes(q) ||
      u.address.toLowerCase().includes(q) ||
      (u.licenseNumber && u.licenseNumber.toLowerCase().includes(q)),
  );
});

function openRegisterLicenseModal(u: Unit): void {
  activeUnit.value = u;
  licenseNumberInput.value = u.licenseNumber || '';
  licenseFileDataUrl.value = u.licenseFileUrl || '';
  licenseFileName.value = u.licenseFileUrl ? 'فایل پروانه قبلی ثبت شده است' : '';
  licenseNotesInput.value = '';
  showLicenseModal.value = true;
}

function handleFileChange(event: Event): void {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  if (!file) return;
  if (file.size > 5 * 1024 * 1024) {
    $q.notify({
      type: 'warning',
      message: 'حجم فایل اسکن پروانه کسب نباید بیشتر از ۵ مگابایت باشد.',
      position: 'top',
    });
    return;
  }
  licenseFileName.value = file.name;
  const reader = new FileReader();
  reader.onload = () => {
    if (typeof reader.result === 'string') {
      licenseFileDataUrl.value = reader.result;
    }
  };
  reader.readAsDataURL(file);
}

function submitLicense(): void {
  if (!activeUnit.value) return;
  if (!licenseNumberInput.value.trim()) {
    $q.notify({
      type: 'warning',
      message: 'لطفاً شماره پروانه کسب / شناسه صنفی را وارد نمایید.',
      position: 'top',
    });
    return;
  }
  if (!licenseFileDataUrl.value) {
    $q.notify({
      type: 'warning',
      message: 'لطفاً فایل اسکن‌شده پروانه کسب را انتخاب و بارگذاری نمایید.',
      position: 'top',
    });
    return;
  }

  savingLicense.value = true;
  const user = sessionStore.session?.name || 'کاربر سامانه';
  unitsStore.registerUnitLicense(
    activeUnit.value.id,
    licenseNumberInput.value.trim(),
    licenseFileDataUrl.value,
    licenseNotesInput.value.trim(),
    user,
  );
  savingLicense.value = false;
  showLicenseModal.value = false;

  $q.notify({
    type: 'positive',
    message: `پروانه کسب واحد صنفی «${activeUnit.value.name}» ثبت شد و پرونده از چرخه بازرسی ماده ۲۷ خارج گردید.`,
    position: 'top',
    timeout: 4000,
  });
}

function getDownloadExt(dataUrl?: string): string {
  if (!dataUrl) return 'png';
  if (dataUrl.startsWith('data:application/pdf')) return 'pdf';
  if (dataUrl.startsWith('data:image/jpeg')) return 'jpg';
  return 'png';
}
</script>

<template>
  <div class="license-page" dir="rtl" data-testid="inspector-license-page">
    <div class="page-header-card shadow-card">
      <div class="header-main">
        <div class="header-icon">
          <FileCheck class="w-6 h-6" />
        </div>
        <div>
          <h1 class="page-title">دریافت پروانه کسب و خاتمه چرخه بازرسی (ماده ۲۷)</h1>
          <p class="page-subtitle">
            ثبت و بایگانی فایل اسکن‌شده پروانه کسب و خروج خودکار واحد صنفی از چرخه بازرسی ماده ۲۷
          </p>
        </div>
      </div>
      <div class="commerce-future-badge">
        <Info class="w-4 h-4 flex-shrink-0" />
        <span>آماده اتصال به وب‌سرویس «سامانه احکام تجارت» جهت استعلام برخط پروانه کسب</span>
      </div>
    </div>

    <div class="filters-bar shadow-card">
      <div class="search-box">
        <Search class="w-4 h-4 search-icon" />
        <input
          v-model="searchQuery"
          type="text"
          class="search-input"
          placeholder="جستجوی نام واحد صنفی، متصدی، کدملی، اتحادیه یا شماره پروانه..."
          data-testid="license-search-input"
        />
      </div>
      <div class="filter-pills">
        <button
          type="button"
          class="pill-btn"
          :class="{ active: filterMode === 'all' }"
          @click="filterMode = 'all'"
        >
          همه واحدها ({{ fa(roleScopedUnits.length) }})
        </button>
        <button
          type="button"
          class="pill-btn"
          :class="{ active: filterMode === 'pending' }"
          @click="filterMode = 'pending'"
        >
          در انتظار پروانه کسب
        </button>
        <button
          type="button"
          class="pill-btn"
          :class="{ active: filterMode === 'licensed' }"
          @click="filterMode = 'licensed'"
        >
          دارای پروانه کسب ثبت‌شده
        </button>
      </div>
    </div>

    <!-- Desktop Table -->
    <div class="table-card shadow-card desktop-only-view">
      <table class="license-table">
        <thead>
          <tr>
            <th>نام واحد صنفی و اتحادیه</th>
            <th>متصدی و کدملی</th>
            <th>شماره همراه</th>
            <th>منطقه و نشانی</th>
            <th>علت بازرسی</th>
            <th>وضعیت پروانه کسب</th>
            <th>عملیات و فایل پروانه</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="filteredUnits.length === 0">
            <td colspan="7" class="empty-cell">واحد صنفی مطابق با فیلتر انتخابی یافت نشد.</td>
          </tr>
          <tr v-for="u in filteredUnits" :key="u.id" :data-testid="`row-license-unit-${u.id}`">
            <td>
              <div class="cell-col">
                <span class="font-bold">{{ u.name }}</span>
                <span class="sub-chip">{{ u.union }}</span>
              </div>
            </td>
            <td>
              <div class="cell-col">
                <span>{{ u.operator }}</span>
                <span class="text-muted">کدملی: {{ fa(u.nationalId || '—') }}</span>
              </div>
            </td>
            <td dir="ltr">{{ fa(u.mobile || '—') }}</td>
            <td>
              <div class="cell-col">
                <span>{{ u.region }}</span>
                <span class="text-muted">{{ u.address }}</span>
              </div>
            </td>
            <td>{{ u.violation || 'ماده ۲۷ قانون نظام صنفی' }}</td>
            <td>
              <span
                v-if="u.status === 'licensed' || u.hasLicense"
                class="status-pill is-licensed"
              >
                دارای پروانه کسب {{ u.licenseNumber ? `(${fa(u.licenseNumber)})` : '' }}
              </span>
              <span v-else class="status-pill is-pending">
                {{ statusLabels[u.status] || u.status }}
              </span>
            </td>
            <td>
              <div class="actions-row">
                <button
                  type="button"
                  class="btn-register-license"
                  :data-testid="`btn-open-license-modal-${u.id}`"
                  @click="openRegisterLicenseModal(u)"
                >
                  <Upload class="w-3.5 h-3.5" />
                  <span>{{ u.licenseFileUrl ? 'بروزرسانی پروانه' : 'ثبت پروانه کسب' }}</span>
                </button>
                <a
                  v-if="u.licenseFileUrl"
                  :href="u.licenseFileUrl"
                  :download="`parvaneh-${u.licenseNumber || u.id}.${getDownloadExt(u.licenseFileUrl)}`"
                  class="btn-download-license"
                  :data-testid="`btn-download-license-${u.id}`"
                >
                  <Download class="w-3.5 h-3.5" />
                  <span>دریافت فایل</span>
                </a>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Mobile Cards -->
    <div class="mobile-only-view">
      <div v-if="filteredUnits.length === 0" class="empty-cell shadow-card">
        واحد صنفی مطابق با فیلتر انتخابی یافت نشد.
      </div>
      <div
        v-for="u in filteredUnits"
        :key="`mob-lic-${u.id}`"
        class="mobile-license-card shadow-card"
      >
        <div class="mlc-header">
          <div>
            <h3 class="mlc-title">{{ u.name }}</h3>
            <span class="sub-chip">{{ u.union }}</span>
          </div>
          <span
            v-if="u.status === 'licensed' || u.hasLicense"
            class="status-pill is-licensed"
          >
            دارای پروانه کسب
          </span>
          <span v-else class="status-pill is-pending">
            {{ statusLabels[u.status] || u.status }}
          </span>
        </div>
        <div class="mlc-body">
          <div class="mlc-row">
            <User class="w-3.5 h-3.5 text-muted" />
            <span>متصدی: <strong>{{ u.operator }}</strong> (کدملی: {{ fa(u.nationalId || '—') }})</span>
          </div>
          <div class="mlc-row">
            <Phone class="w-3.5 h-3.5 text-muted" />
            <span>تماس: {{ fa(u.mobile || '—') }}</span>
          </div>
          <div class="mlc-row">
            <MapPin class="w-3.5 h-3.5 text-muted" />
            <span>{{ u.region }} · {{ u.address }}</span>
          </div>
          <div v-if="u.licenseNumber" class="mlc-row">
            <Building2 class="w-3.5 h-3.5 text-muted" />
            <span>شماره پروانه کسب: <strong>{{ fa(u.licenseNumber) }}</strong></span>
          </div>
        </div>
        <div class="mlc-footer">
          <button
            type="button"
            class="btn-register-license"
            @click="openRegisterLicenseModal(u)"
          >
            <Upload class="w-3.5 h-3.5" />
            <span>{{ u.licenseFileUrl ? 'بروزرسانی پروانه' : 'ثبت پروانه کسب' }}</span>
          </button>
          <a
            v-if="u.licenseFileUrl"
            :href="u.licenseFileUrl"
            :download="`parvaneh-${u.licenseNumber || u.id}.${getDownloadExt(u.licenseFileUrl)}`"
            class="btn-download-license"
          >
            <Download class="w-3.5 h-3.5" />
            <span>دریافت فایل پروانه</span>
          </a>
        </div>
      </div>
    </div>

    <!-- Modal for Registering Scanned Business License -->
    <q-dialog v-model="showLicenseModal">
      <div class="license-modal-card" dir="rtl" data-testid="register-license-dialog">
        <div class="modal-header">
          <h3 class="modal-title">ثبت پروانه کسب — {{ activeUnit?.name }}</h3>
          <button type="button" class="close-btn" @click="showLicenseModal = false">
            <X class="w-4 h-4" />
          </button>
        </div>
        <div class="modal-body">
          <div class="form-group">
            <label class="form-label">شماره پروانه کسب / شناسه صنفی:</label>
            <input
              v-model="licenseNumberInput"
              type="text"
              class="form-input"
              placeholder="مثال: ۱۴۰۵/۲۷/۹۸۴۱۲"
              data-testid="input-license-number"
            />
          </div>
          <div class="form-group">
            <label class="form-label">بارگذاری فایل اسکن‌شده پروانه کسب (تصویر یا PDF):</label>
            <input
              type="file"
              accept="image/*,.pdf"
              class="form-file-input"
              data-testid="input-license-file"
              @change="handleFileChange"
            />
            <span v-if="licenseFileName" class="file-chosen-hint">
              فایل انتخاب‌شده: {{ licenseFileName }}
            </span>
          </div>
          <div class="form-group">
            <label class="form-label">توضیحات تکمیلی (اختیاری):</label>
            <input
              v-model="licenseNotesInput"
              type="text"
              class="form-input"
              placeholder="توضیحات..."
              data-testid="input-license-notes"
            />
          </div>
        </div>
        <div class="modal-footer">
          <button type="button" class="btn-cancel" @click="showLicenseModal = false">انصراف</button>
          <button
            type="button"
            class="btn-submit"
            :disabled="savingLicense"
            data-testid="btn-submit-license"
            @click="submitLicense"
          >
            <CheckCircle2 class="w-4 h-4" />
            <span>ثبت پروانه کسب و خاتمه چرخه بازرسی</span>
          </button>
        </div>
      </div>
    </q-dialog>
  </div>
</template>

<style scoped lang="scss">
.license-page {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  max-width: 82rem;
  margin-inline: auto;
  padding: 1rem;
}
.page-header-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.1rem 1.25rem;
  border-radius: 0.9rem;
  background-color: var(--card);
  border: 1px solid var(--border);
}
.header-main {
  display: flex;
  align-items: center;
  gap: 0.85rem;
}
.header-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 2.8rem;
  height: 2.8rem;
  border-radius: 0.75rem;
  background-color: rgba(16, 185, 129, 0.14);
  color: #059669;
}
.page-title {
  margin: 0;
  font-size: 1.05rem;
  font-weight: 800;
}
.page-subtitle {
  margin: 0.2rem 0 0;
  font-size: 0.78rem;
  color: var(--muted-foreground);
}
.commerce-future-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.4rem;
  padding: 0.4rem 0.75rem;
  border-radius: 0.5rem;
  background-color: rgba(37, 99, 235, 0.08);
  border: 1px dashed rgba(37, 99, 235, 0.35);
  color: var(--primary, #2563eb);
  font-size: 0.74rem;
  font-weight: 600;
}
.filters-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.85rem 1rem;
  border-radius: 0.85rem;
  background-color: var(--card);
  border: 1px solid var(--border);
}
.search-box {
  position: relative;
  flex: 1;
  min-width: 16rem;
  display: flex;
  align-items: center;
}
.search-icon {
  position: absolute;
  inset-inline-start: 0.7rem;
  color: var(--muted-foreground);
}
.search-input {
  width: 100%;
  height: 2.35rem;
  padding-inline-start: 2.1rem;
  padding-inline-end: 0.75rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--foreground);
  font-size: 0.8rem;
}
.filter-pills {
  display: flex;
  flex-wrap: wrap;
  gap: 0.4rem;
}
.pill-btn {
  padding: 0.38rem 0.75rem;
  border-radius: 0.5rem;
  border: 1px solid var(--border);
  background-color: var(--background);
  color: var(--muted-foreground);
  font-size: 0.76rem;
  font-weight: 600;
  cursor: pointer;
  &.active {
    background-color: var(--primary, #2563eb);
    border-color: var(--primary, #2563eb);
    color: #ffffff;
  }
}
.table-card {
  border-radius: 0.9rem;
  background-color: var(--card);
  border: 1px solid var(--border);
  overflow-x: auto;
}
.license-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.8rem;
  th, td {
    padding: 0.75rem 0.85rem;
    text-align: start;
    border-bottom: 1px solid var(--border);
    vertical-align: middle;
  }
  th {
    background-color: var(--muted);
    font-weight: 700;
    color: var(--muted-foreground);
    white-space: nowrap;
  }
}
.cell-col {
  display: flex;
  flex-direction: column;
  gap: 0.2rem;
}
.sub-chip {
  font-size: 0.7rem;
  color: var(--muted-foreground);
}
.status-pill {
  display: inline-flex;
  align-items: center;
  padding: 0.2rem 0.6rem;
  border-radius: 999px;
  font-size: 0.72rem;
  font-weight: 700;
  white-space: nowrap;
  &.is-licensed { background-color: rgba(16, 185, 129, 0.16); color: #047857; }
  &.is-pending { background-color: rgba(245, 158, 11, 0.16); color: #b45309; }
}
.actions-row {
  display: flex;
  flex-wrap: wrap;
  gap: 0.4rem;
}
.btn-register-license {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.32rem 0.65rem;
  border-radius: 0.45rem;
  border: none;
  background-color: #059669;
  color: #ffffff;
  font-size: 0.74rem;
  font-weight: 700;
  cursor: pointer;
  &:hover { opacity: 0.92; }
}
.btn-download-license {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.32rem 0.65rem;
  border-radius: 0.45rem;
  border: 1px solid rgba(37, 99, 235, 0.35);
  background-color: rgba(37, 99, 235, 0.08);
  color: var(--primary, #2563eb);
  font-size: 0.74rem;
  font-weight: 700;
  text-decoration: none;
}
.empty-cell {
  text-align: center;
  padding: 2rem;
  color: var(--muted-foreground);
}
.desktop-only-view { display: block; }
.mobile-only-view { display: none; }
@media (max-width: 768px) {
  .desktop-only-view { display: none; }
  .mobile-only-view {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
  }
  .mobile-license-card {
    display: flex;
    flex-direction: column;
    gap: 0.55rem;
    padding: 0.85rem;
    border-radius: 0.85rem;
    background-color: var(--card);
    border: 1px solid var(--border);
  }
  .mlc-header {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 0.5rem;
    border-bottom: 1px solid var(--border);
    padding-bottom: 0.45rem;
  }
  .mlc-title { margin: 0; font-size: 0.88rem; font-weight: 700; }
  .mlc-body { display: flex; flex-direction: column; gap: 0.35rem; font-size: 0.78rem; }
  .mlc-row { display: flex; align-items: center; gap: 0.4rem; }
  .mlc-footer { display: flex; flex-wrap: wrap; gap: 0.5rem; padding-top: 0.35rem; }
}
.license-modal-card {
  width: min(94vw, 32rem);
  background-color: var(--card, #ffffff);
  color: var(--foreground, #0f172a);
  border-radius: 0.85rem;
  border: 1px solid var(--border, #e2e8f0);
  overflow: hidden;
}
.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.9rem 1.1rem;
  border-bottom: 1px solid var(--border, #e2e8f0);
  background-color: var(--secondary, #f8fafc);
}
.modal-title { margin: 0; font-size: 0.92rem; font-weight: 700; }
.close-btn { border: none; background: transparent; cursor: pointer; color: var(--muted-foreground); }
.modal-body {
  padding: 1.1rem;
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
}
.form-group { display: flex; flex-direction: column; gap: 0.35rem; }
.form-label { font-size: 0.78rem; font-weight: 700; }
.form-input, .form-file-input {
  width: 100%;
  padding: 0.45rem 0.7rem;
  border-radius: 0.45rem;
  border: 1px solid var(--border, #cbd5e1);
  background-color: var(--background, #ffffff);
  color: var(--foreground, #0f172a);
  font-size: 0.8rem;
}
.file-chosen-hint { font-size: 0.73rem; color: #059669; font-weight: 600; }
.modal-footer {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.6rem;
  padding: 0.85rem 1.1rem;
  border-top: 1px solid var(--border, #e2e8f0);
  background-color: var(--secondary, #f8fafc);
}
.btn-cancel {
  padding: 0.42rem 0.9rem;
  border-radius: 0.45rem;
  border: 1px solid var(--border);
  background: transparent;
  font-size: 0.78rem;
  cursor: pointer;
}
.btn-submit {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  padding: 0.45rem 1rem;
  border-radius: 0.45rem;
  border: none;
  background-color: #059669;
  color: #ffffff;
  font-size: 0.78rem;
  font-weight: 700;
  cursor: pointer;
}
</style>
