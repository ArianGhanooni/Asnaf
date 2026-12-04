<script setup lang="ts">
import { ref, computed, watch, onMounted } from 'vue';
import { useSessionStore } from 'src/stores/session';
import { useChamberUsersStore } from 'src/stores/chamberUsers';
import { useUnionsStore } from 'src/stores/unions';
import { useQuasar } from 'quasar';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import { UserPlus, UserCog, X, Eye, EyeOff, ShieldCheck, Check } from 'lucide-vue-next';
import type { Role } from 'src/types/auth';

export type SystemRoleKey = 'admin' | 'bossRoom' | 'room' | 'roomInspector' | 'union' | 'inspector';

interface RoleOption {
  key: SystemRoleKey;
  title: string;
  adminOnly: boolean;
  desc: string;
}

const props = defineProps<{
  modelValue: boolean;
  user?: Record<string, unknown> | null;
}>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'saved', user: Record<string, unknown>): void;
  (e: 'deleted', id: string | number): void;
}>();

const $q = useQuasar();
const sessionStore = useSessionStore();
const chamberUsersStore = useChamberUsersStore();
const unionsStore = useUnionsStore();

onMounted(() => {
  if (unionsStore.unions.length === 0 && !unionsStore.loadingUnions) {
    void unionsStore.fetchUnions();
  }
});

const showPassword = ref(false);
const isSaving = ref(false);

const isCurrentAdmin = computed<boolean>(() => sessionStore.session?.role === 'admin');

const systemRoleOptions: RoleOption[] = [
  { key: 'admin', title: 'مدیر سامانه', adminOnly: true, desc: 'دسترسی کامل حاکمیتی و فنی سامانه' },
  { key: 'bossRoom', title: 'مدیر اتاق اصناف', adminOnly: false, desc: 'مدیریت عالیه و نظارت بر کلیه بخش‌های اتاق اصناف' },
  { key: 'room', title: 'کاربر اتاق اصناف', adminOnly: false, desc: 'مدیریت نظارت، بازرسی‌ها و عملیات روزمره اتاق اصناف' },
  { key: 'roomInspector', title: 'بازرس اتاق اصناف', adminOnly: false, desc: 'بازرسی تخصصی وابسته به اتاق اصناف' },
  { key: 'union', title: 'کاربر اتحادیه', adminOnly: false, desc: 'پایش و مدیریت واحدهای صنفی تحت پوشش اتحادیه' },
  { key: 'inspector', title: 'بازرسان افتخاری', adminOnly: false, desc: 'ثبت و پیگیری میدانی بازرسی‌ها و نظارت افتخاری' },
];

const availableRoles = computed(() => {
  if (isCurrentAdmin.value) return systemRoleOptions;
  return systemRoleOptions.filter((r) => !r.adminOnly);
});

const form = ref<{
  firstName: string;
  lastName: string;
  username: string;
  nationalId: string;
  mobile: string;
  role: SystemRoleKey;
  password: string;
  unionId: string | null;
  selectedUnionIds: string[];
  isAllUnions: boolean;
  isActive: boolean;
}>({
  firstName: '',
  lastName: '',
  username: '',
  nationalId: '',
  mobile: '',
  role: 'room',
  password: '',
  unionId: null,
  selectedUnionIds: [],
  isAllUnions: false,
  isActive: true,
});

const unionOptions = computed(() => {
  return unionsStore.unions.map((u) => ({
    label: `${u.name}${u.categoryTitle ? ` (${u.categoryTitle})` : ''}`,
    value: u.id,
  }));
});

watch(
  () => [props.user, props.modelValue],
  () => {
    showPassword.value = false;
    if (props.user) {
      const u = props.user as Record<string, unknown>;
      const currentRole = (u.role as SystemRoleKey) || 'room';
      let fn = String(u.firstName || '');
      let ln = String(u.lastName || '');
      if (!fn && !ln && u.fullName) {
        const parts = String(u.fullName).trim().split(' ');
        fn = parts[0] || '';
        ln = parts.slice(1).join(' ') || '';
      }
      const rawUnionIds = Array.isArray(u.unionIds) ? (u.unionIds as string[]) : [];
      const singleUnionId = (u.unionId as string) || null;
      const initialSelected = rawUnionIds.length > 0 ? rawUnionIds : singleUnionId ? [singleUnionId] : [];
      const initialIsAll = Boolean(u.isAllUnions);

      form.value = {
        firstName: fn,
        lastName: ln,
        username: String(u.username || ''),
        nationalId: String(u.nationalId || ''),
        mobile: String(u.mobile || ''),
        role: currentRole === 'admin' && !isCurrentAdmin.value ? 'room' : currentRole,
        password: '',
        unionId: singleUnionId,
        selectedUnionIds: initialSelected,
        isAllUnions: initialIsAll,
        isActive: u.isActive !== false,
      };
    } else {
      form.value = {
        firstName: '',
        lastName: '',
        username: '',
        nationalId: '',
        mobile: '',
        role: 'room',
        password: '',
        unionId: null,
        selectedUnionIds: [],
        isAllUnions: false,
        isActive: true,
      };
    }
  },
  { immediate: true }
);

const selectedRoleInfo = computed(() => systemRoleOptions.find((r) => r.key === form.value.role));

async function handleSave(): Promise<void> {
  const f = form.value;
  if (!f.firstName.trim() || !f.lastName.trim() || !f.username.trim() || !f.nationalId.trim() || !f.mobile.trim()) {
    $q.notify({ type: 'warning', message: 'لطفاً تمامی فیلدهای الزامی را تکمیل فرمایید.' });
    return;
  }
  if (f.role === 'admin' && !isCurrentAdmin.value) {
    $q.notify({ type: 'negative', message: 'تنها مدیر ارشد سامانه مجاز به انتساب نقش ادمین است.' });
    return;
  }
  if (f.role === 'inspector' && !f.isAllUnions && f.selectedUnionIds.length === 0) {
    $q.notify({ type: 'warning', message: 'لطفاً حداقل یک اتحادیه برای بازرس انتخاب فرمایید.' });
    return;
  }
  if (f.role === 'union' && !f.unionId) {
    $q.notify({ type: 'warning', message: 'لطفاً اتحادیه متبوع را انتخاب فرمایید.' });
    return;
  }
  if (!props.user && !f.password.trim()) {
    $q.notify({ type: 'warning', message: 'لطفاً کلمه عبور را برای حساب جدید وارد فرمایید.' });
    return;
  }

  isSaving.value = true;
  try {
    const roleOpt = systemRoleOptions.find((r) => r.key === f.role);
    const roleTitle = roleOpt ? roleOpt.title : f.role;
    const fullName = `${f.firstName.trim()} ${f.lastName.trim()}`.trim();

    if (props.user) {
      const userId = String((props.user as any).id);
      const updated = await chamberUsersStore.updateUnifiedUser(userId, {
        firstName: f.firstName.trim(),
        lastName: f.lastName.trim(),
        fullName,
        nationalId: f.nationalId.trim(),
        mobile: f.mobile.trim(),
        password: f.password.trim() || undefined,
        role: f.role,
        roleTitle,
        unionId: f.role === 'inspector' ? (f.selectedUnionIds[0] || null) : f.unionId,
        unionIds: f.role === 'inspector' ? (f.isAllUnions ? [] : f.selectedUnionIds) : (f.unionId ? [f.unionId] : []),
        isAllUnions: f.role === 'inspector' ? f.isAllUnions : false,
      });

      $q.notify({
        type: 'positive',
        message: `اطلاعات کاربر «${updated.fullName}» با موفقیت ویرایش شد.`,
        position: 'top',
      });
      emit('saved', updated as unknown as Record<string, unknown>);
      emit('update:modelValue', false);
    } else {
      const created = await chamberUsersStore.createUnifiedUser({
        firstName: f.firstName.trim(),
        lastName: f.lastName.trim(),
        fullName,
        username: f.username.trim(),
        nationalId: f.nationalId.trim(),
        mobile: f.mobile.trim(),
        password: f.password.trim(),
        role: f.role,
        roleTitle,
        unionId: f.role === 'inspector' ? (f.selectedUnionIds[0] || null) : f.unionId,
        unionIds: f.role === 'inspector' ? (f.isAllUnions ? [] : f.selectedUnionIds) : (f.unionId ? [f.unionId] : []),
        isAllUnions: f.role === 'inspector' ? f.isAllUnions : false,
      });

      $q.notify({
        type: 'positive',
        message: `حساب کاربری «${created.fullName}» با موفقیت ایجاد شد.`,
        position: 'top',
      });
      emit('saved', created as unknown as Record<string, unknown>);
      emit('update:modelValue', false);
    }
  } catch (err: unknown) {
    const errorMsg =
      err && typeof err === 'object' && 'response' in err
        ? ((err as { response?: { data?: { message?: string } | string } }).response?.data)
        : 'خطا در برقراری ارتباط با سرور.';
    const finalMsg = typeof errorMsg === 'object' && errorMsg?.message ? errorMsg.message : String(errorMsg ?? 'خطا در پردازش درخواست');
    $q.notify({ type: 'negative', message: finalMsg, position: 'top' });
  } finally {
    isSaving.value = false;
  }
}
</script>

<template>
  <q-dialog
    :model-value="modelValue"
    persistent
    transition-show="scale"
    transition-hide="scale"
    @update:model-value="emit('update:modelValue', $event)"
  >
    <q-card class="user-manage-card" dir="rtl" data-testid="chamber-user-manage-dialog">
      <q-card-section class="modal-header">
        <div class="header-content">
          <div class="header-icon-wrap">
            <component :is="user ? UserCog : UserPlus" class="w-5 h-5 text-primary" />
          </div>
          <div>
            <h3 class="header-title">{{ user ? 'ویرایش کاربر' : 'تعریف کاربر جدید سامانه' }}</h3>
          </div>
        </div>
        <button type="button" class="btn-close" @click="emit('update:modelValue', false)">
          <X class="w-4 h-4" />
        </button>
      </q-card-section>

      <q-separator />

      <q-card-section class="modal-body">
        <form @submit.prevent="handleSave" class="form-grid" autocomplete="off">
          <div class="form-group full-width">
            <label class="form-label" for="user-role-select">نقش کاربری در سامانه:</label>
            <AutoCompleteSelect
              :model-value="form.role"
              :options="availableRoles.map((r) => ({ label: r.title, value: r.key }))"
              test-id="select-chamber-user-role"
              placeholder="جستجو و انتخاب نقش..."
              @update:model-value="(val) => { if (val) form.role = String(val) as any; }"
            />
            <div v-if="selectedRoleInfo" class="role-desc-box">
              <ShieldCheck class="w-4 h-4 text-primary shrink-0" />
              <span class="text-xs text-muted">{{ selectedRoleInfo.desc }}</span>
            </div>
          </div>

          <!-- اتحادیه متبوع برای نقش اتحادیه -->
          <div v-if="form.role === 'union'" class="form-group full-width">
            <label class="form-label" for="user-union-select">اتحادیه متبوع:</label>
            <AutoCompleteSelect
              :model-value="form.unionId"
              :options="unionsStore.unions.map((u) => ({ label: `${u.name}${u.categoryTitle ? ` (${u.categoryTitle})` : ''}`, value: u.id }))"
              :clearable="true"
              placeholder="-- انتخاب اتحادیه صنفی --"
              @update:model-value="(val) => { form.unionId = val ? String(val) : null; }"
            />
          </div>

          <!-- انتخاب اتحادیه‌ها برای بازرسان افتخاری (چند اتحادیه یا همه) -->
          <div v-else-if="form.role === 'inspector'" class="form-group full-width inspector-unions-box">
            <div class="row items-center justify-between q-mb-xs">
              <label class="form-label">اتحادیه‌های تحت پوشش بازرس:</label>
              <q-checkbox
                v-model="form.isAllUnions"
                label="انتخاب کلیه اتحادیه‌ها"
                dense
                color="primary"
                class="text-xs"
              />
            </div>

            <div v-if="form.isAllUnions" class="all-unions-badge q-pa-sm">
              <span>کلیه اتحادیه‌های فعال شهرستان اهواز تحت پوشش بازرسی این کاربر قرار می‌گیرند.</span>
            </div>

            <div v-else class="multi-select-wrap">
              <q-select
                v-model="form.selectedUnionIds"
                :options="unionOptions"
                multiple
                use-chips
                emit-value
                map-options
                dense
                outlined
                options-dense
                class="inspector-unions-select"
                popup-content-class="inspector-unions-popup"
                placeholder="انتخاب یک یا چند اتحادیه صنفی..."
              >
                <template #no-option>
                  <q-item>
                    <q-item-section class="text-grey">موردی یافت نشد</q-item-section>
                  </q-item>
                </template>
              </q-select>
            </div>
          </div>

          <div class="form-group">
            <label class="form-label" for="user-firstname">
              نام:
              <span v-if="!isCurrentAdmin && user" class="text-xs text-muted font-normal mr-1">(تنها مدیر سامانه مجاز به ویرایش است)</span>
            </label>
            <input
              id="user-firstname"
              v-model="form.firstName"
              type="text"
              required
              autocomplete="off"
              class="form-input"
              :readonly="!isCurrentAdmin && !!user"
              :disabled="!isCurrentAdmin && !!user"
              :class="{ 'opacity-60 bg-gray-100 cursor-not-allowed': !isCurrentAdmin && !!user }"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="user-lastname">
              نام خانوادگی:
              <span v-if="!isCurrentAdmin && user" class="text-xs text-muted font-normal mr-1">(تنها مدیر سامانه مجاز به ویرایش است)</span>
            </label>
            <input
              id="user-lastname"
              v-model="form.lastName"
              type="text"
              required
              autocomplete="off"
              class="form-input"
              :readonly="!isCurrentAdmin && !!user"
              :disabled="!isCurrentAdmin && !!user"
              :class="{ 'opacity-60 bg-gray-100 cursor-not-allowed': !isCurrentAdmin && !!user }"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="user-nationalid">کد ملی (۱۰ رقم):</label>
            <input id="user-nationalid" v-model="form.nationalId" type="text" maxlength="10" required autocomplete="off" class="form-input ltr-input" />
          </div>

          <div class="form-group">
            <label class="form-label" for="user-mobile">شماره همراه (۱۱ رقم):</label>
            <input id="user-mobile" v-model="form.mobile" type="tel" maxlength="11" required autocomplete="off" class="form-input ltr-input" />
          </div>

          <div class="form-group">
            <label class="form-label" for="user-username">نام کاربری (جهت ورود):</label>
            <input
              id="user-username"
              v-model="form.username"
              type="text"
              dir="ltr"
              :readonly="!!user"
              :disabled="!!user"
              required
              autocomplete="off"
              class="form-input ltr-input"
              :class="{ 'opacity-60 bg-gray-100 cursor-not-allowed': !!user }"
            />
          </div>

          <div class="form-group">
            <label class="form-label" for="user-password">{{ user ? 'کلمه عبور جدید (اختیاری جهت بازیابی رمز):' : 'کلمه عبور جهت ورود:' }}</label>
            <div class="password-wrap">
              <input
                id="user-password"
                v-model="form.password"
                :type="showPassword ? 'text' : 'password'"
                :required="!user"
                dir="ltr"
                placeholder=""
                autocomplete="new-password"
                class="form-input ltr-input password-field"
                style="padding-left: 3rem !important; padding-right: 0.75rem !important;"
              />
              <button type="button" class="btn-eye" @click="showPassword = !showPassword" tabindex="-1">
                <component :is="showPassword ? EyeOff : Eye" class="w-3.5 h-3.5" />
              </button>
            </div>
          </div>
        </form>
      </q-card-section>

      <q-separator />

      <q-card-section class="modal-footer">
        <button type="button" class="btn-cancel" :disabled="isSaving" @click="emit('update:modelValue', false)">انصراف</button>
        <button type="button" class="btn-save" :disabled="isSaving" data-testid="btn-save-chamber-user" @click="handleSave">
          <q-spinner v-if="isSaving" size="18px" class="ml-1" />
          <Check v-else class="w-4 h-4 ml-1" />
          <span>{{ isSaving ? 'در حال ثبت...' : user ? 'ذخیره تغییرات' : 'ایجاد حساب کاربری' }}</span>
        </button>
      </q-card-section>
    </q-card>
  </q-dialog>
</template>

<style scoped>
.user-manage-card {
  width: 100%;
  max-width: 36rem;
  max-height: 90vh;
  display: flex;
  flex-direction: column;
  border-radius: var(--radius-xl, 1rem);
  background-color: var(--card, #111827);
  color: var(--card-foreground, #f8fafc);
  border: 1px solid var(--border, #1e293b);
  box-shadow: 0 20px 45px rgba(0, 0, 0, 0.4);
  overflow: hidden;
}
.modal-header {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted, #1e293b);
}
.header-content { display: flex; align-items: center; gap: 0.75rem; }
.header-icon-wrap {
  display: grid;
  place-items: center;
  width: 2.25rem;
  height: 2.25rem;
  border-radius: 0.5rem;
  background-color: rgba(59, 130, 246, 0.15);
}
.header-title { margin: 0; font-size: 1rem; font-weight: 700; color: var(--foreground, #f8fafc); }
.header-subtitle { margin: 0.125rem 0 0; font-size: 0.75rem; color: var(--muted-foreground, #94a3b8); }
.btn-close {
  background: none;
  border: none;
  padding: 0.35rem;
  color: var(--muted-foreground, #94a3b8);
  cursor: pointer;
  border-radius: 0.375rem;
}
.btn-close:hover { color: var(--foreground, #f8fafc); }
.modal-body { flex: 1 1 auto; overflow-y: auto; padding: 1.25rem; background-color: var(--card, #111827); }
.form-grid { display: grid; grid-template-columns: repeat(2, 1fr); gap: 0.875rem; }
@media (max-width: 640px) { .form-grid { grid-template-columns: 1fr; } }
.full-width { grid-column: 1 / -1 !important; width: 100% !important; }
.form-group { display: flex; flex-direction: column; gap: 0.35rem; }
.form-label { font-size: 0.8125rem; font-weight: 600; color: var(--foreground, #f8fafc); }
.form-input, .form-select {
  width: 100%;
  padding: 0.55rem 0.75rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
  background-color: var(--background, #090d16) !important;
  color: var(--foreground, #f8fafc) !important;
  font-size: 0.875rem;
  box-sizing: border-box;
}
.form-input:focus, .form-select:focus {
  outline: none;
  border-color: var(--primary, #3b82f6) !important;
  box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.25);
}
.form-input.ltr-input { direction: ltr; text-align: left; }
.form-input:-webkit-autofill,
.form-input:-webkit-autofill:hover,
.form-input:-webkit-autofill:focus,
.form-input:-webkit-autofill:active,
.form-select:-webkit-autofill {
  -webkit-box-shadow: 0 0 0 1000px #090d16 inset !important;
  box-shadow: 0 0 0 1000px #090d16 inset !important;
  -webkit-text-fill-color: #f8fafc !important;
  caret-color: #f8fafc !important;
  transition: background-color 500000s ease-in-out 0s !important;
}
.role-desc-box {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-top: 0.25rem;
  padding: 0.4rem 0.625rem;
  border-radius: var(--radius-sm, 0.375rem);
  background-color: var(--muted, #1e293b);
  border: 1px solid var(--border, #1e293b);
}
.password-wrap { position: relative; display: flex; align-items: center; width: 100%; }
.password-wrap .password-field {
  padding-left: 3rem !important;
  padding-right: 0.75rem !important;
  direction: ltr !important;
  text-align: left !important;
}
.password-wrap .btn-eye {
  position: absolute;
  left: 0.65rem !important;
  right: auto !important;
  top: 50%;
  transform: translateY(-50%);
  background: none;
  border: none;
  color: var(--muted-foreground, #94a3b8);
  cursor: pointer;
  display: grid;
  place-items: center;
  padding: 0.25rem;
  z-index: 2;
}
.password-wrap .btn-eye:hover { color: var(--foreground, #f8fafc); }
.modal-footer {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.875rem 1.25rem;
  background-color: var(--muted, #1e293b);
}
.btn-cancel {
  padding: 0.5rem 1.25rem;
  border-radius: var(--radius-md, 0.375rem);
  border: 1px solid var(--border, #1e293b);
  background: var(--card, #111827);
  color: var(--foreground, #f8fafc);
  font-size: 0.8125rem;
  font-weight: 500;
  cursor: pointer;
}
.btn-cancel:hover:not(:disabled) { background-color: var(--muted, #1e293b); }
.btn-save {
  display: inline-flex;
  align-items: center;
  gap: 0.375rem;
  padding: 0.5rem 1.5rem;
  border-radius: var(--radius-md, 0.375rem);
  border: none;
  background-color: var(--primary, #3b82f6);
  color: #ffffff;
  font-size: 0.8125rem;
  font-weight: 600;
  cursor: pointer;
}
.btn-save:hover:not(:disabled) { opacity: 0.9; }
.btn-save:disabled, .btn-cancel:disabled { opacity: 0.5; cursor: not-allowed; }

.all-unions-badge {
  padding: 0.6rem 0.85rem;
  background-color: rgba(59, 130, 246, 0.1);
  border: 1px dashed rgba(59, 130, 246, 0.35);
  border-radius: var(--radius-md, 0.375rem);
  color: #60a5fa;
  font-size: 0.8125rem;
}
.multi-select-wrap :deep(.q-field__control) {
  background-color: var(--background, #090d16) !important;
  color: var(--foreground, #f8fafc) !important;
  border-radius: var(--radius-md, 0.375rem);
  min-height: 42px;
}
.multi-select-wrap :deep(.q-chip) {
  background-color: rgba(59, 130, 246, 0.2) !important;
  color: #93c5fd !important;
  border: 1px solid rgba(59, 130, 246, 0.4);
}
</style>
