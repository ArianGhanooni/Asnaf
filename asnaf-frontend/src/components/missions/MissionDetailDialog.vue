<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import type { Mission } from 'src/types/asnaf';
import { missionsApi, type TraceDTO } from 'src/api/missionsApi';
import { fa } from 'src/utils/fa';
import { useQuasar } from 'quasar';
import {
  MapPin,
  Clock,
  UserCheck,
  Building2,
  CheckCircle2,
  X,
  History,
  User,
} from 'lucide-vue-next';

interface Props {
  readonly modelValue: boolean;
  readonly mission: Mission | null;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'status-changed', mission: Mission): void;
}>();

const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

type TimelineTone = 'blue' | 'amber' | 'orange' | 'red' | 'green' | 'slate';

const TRACE_STAGE_MAP: Record<string, { label: string; tone: TimelineTone }> = {
  regional_assigned: { label: 'تخصیص سرکشی منطقه‌ای', tone: 'blue' },
  new_inspection: { label: 'ثبت سرکشی میدانی', tone: 'blue' },
  field_inspection: { label: 'ثبت سرکشی میدانی', tone: 'blue' },
  warning_72h: { label: 'اخطار ۷۲ ساعته', tone: 'amber' },
  warning_1: { label: 'اخطار ۷۲ ساعته', tone: 'amber' },
  amaken_secondary: { label: 'ارجاع / اخطار ثانویه اماکن', tone: 'orange' },
  warning_2: { label: 'ارجاع / اخطار ثانویه اماکن', tone: 'orange' },
  seal_requested: { label: 'صدور دستور پلمپ', tone: 'red' },
  seal_ordered: { label: 'صدور دستور پلمپ', tone: 'red' },
  sealed: { label: 'اجرای پلمپ واحد صنفی', tone: 'red' },
  dismissed: { label: 'منع پیگیری / مختومه', tone: 'green' },
  unsealed: { label: 'فک پلمپ', tone: 'green' },
  completed: { label: 'تکمیل و خاتمه مأموریت', tone: 'green' },
  licensed: { label: 'تکمیل و خاتمه مأموریت', tone: 'green' },
};

function getTraceStageMeta(status: string): { label: string; tone: TimelineTone } {
  const key = (status || '').trim().toLowerCase();
  return TRACE_STAGE_MAP[key] ?? { label: status || 'ثبت وضعیت', tone: 'slate' };
}

function formatTraceDateTime(iso: string): string {
  if (!iso) return '—';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return fa(iso);
  try {
    return new Intl.DateTimeFormat('fa-IR', {
      timeZone: 'Asia/Tehran',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    }).format(date);
  } catch {
    return fa(iso);
  }
}

const loadedTraces = ref<TraceDTO[] | null>(null);
const loadingTraces = ref(false);

watch(
  () => [props.modelValue, props.mission?.backendId, props.mission?.id] as const,
  async ([isOpen, backendId, missionId]) => {
    loadedTraces.value = null;
    const targetId = backendId || (missionId ? String(missionId) : '');
    if (!isOpen || !targetId) return;
    if ((props.mission?.traces?.length ?? 0) > 0) return;

    loadingTraces.value = true;
    try {
      const detail = await missionsApi.getById(targetId);
      loadedTraces.value = detail.traces ?? [];
    } catch {
      loadedTraces.value = [];
    } finally {
      loadingTraces.value = false;
    }
  },
  { immediate: true },
);

const sortedTraces = computed<TraceDTO[]>(() => {
  const list = loadedTraces.value ?? props.mission?.traces ?? [];
  return [...list].sort(
    (a, b) => new Date(a.createAt).getTime() - new Date(b.createAt).getTime(),
  );
});

function toggleStatus(): void {
  if (!props.mission) return;
  const user = sessionStore.session?.name ?? 'مدیر بازرسی';
  unitsStore.toggleMissionStatus(props.mission.id, user);

  $q.notify({
    type: 'positive',
    message: `وضعیت مأموریت کد ${fa(props.mission.id)} به‌روز شد.`,
    position: 'top',
  });

  emit('status-changed', props.mission);
  emit('update:modelValue', false);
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
    <div v-if="mission" class="mission-detail-card" dir="rtl" data-testid="mission-detail-dialog">
      <div class="dialog-header">
        <div>
          <div class="header-tag">کارت شناسنامه مأموریت نظارتی</div>
          <h3 class="dialog-title">مأموریت کد {{ fa(mission.id) }} · {{ mission.place }}</h3>
        </div>
        <button
          type="button"
          class="close-btn"
          @click="emit('update:modelValue', false)"
          data-testid="close-detail-dialog-btn"
          aria-label="بستن"
        >
          <X class="icon-sm" />
        </button>
      </div>

      <div class="dialog-body">
        <div class="detail-grid">
          <div class="detail-item">
            <span class="detail-label">بازرس مجری:</span>
            <span class="detail-val font-bold">
              <UserCheck class="icon-xxs inline-icon text-primary" />
              <span>{{ mission.inspector }}</span>
            </span>
          </div>

          <div class="detail-item">
            <span class="detail-label">منطقه و حوزه نظارتی:</span>
            <span class="detail-val">
              <MapPin class="icon-xxs inline-icon text-muted" />
              <span>{{ mission.region }} ({{ mission.place }})</span>
            </span>
          </div>

          <div class="detail-item">
            <span class="detail-label">وضعیت مأموریت:</span>
            <span :class="['status-badge', mission.status === 'done' ? 'is-done' : 'is-active']">
              {{ mission.status === 'done' ? 'تکمیل‌شده' : 'در حال انجام' }}
            </span>
          </div>

          <div class="detail-item">
            <span class="detail-label">ساعت اعزام / ثبت:</span>
            <span class="detail-val" dir="ltr">
              <Clock class="icon-xxs inline-icon text-muted" />
              <span>{{ fa(mission.time) }}</span>
            </span>
          </div>

          <div v-if="mission.type" class="detail-item col-span-2">
            <span class="detail-label">نوع مأموریت:</span>
            <span class="detail-val">{{ mission.type }}</span>
          </div>

          <div v-if="mission.targetUnit" class="detail-item col-span-2">
            <span class="detail-label">واحد صنفی هدف:</span>
            <span class="detail-val font-bold text-primary">
              <Building2 class="icon-xxs inline-icon" />
              <span>{{ mission.targetUnit }}</span>
            </span>
          </div>
        </div>

        <div v-if="mission.notes" class="notes-box">
          <span class="notes-title">دستور کار و نکات بازرسی:</span>
          <p class="notes-text">{{ mission.notes }}</p>
        </div>

        <div class="timeline-section" data-testid="mission-timeline">
          <div class="timeline-header">
            <div class="timeline-title-wrap">
              <History class="icon-xs text-primary" />
              <span class="timeline-title">چرخه کاری و خط زمانی مأموریت</span>
            </div>
            <span class="timeline-count-badge">{{ fa(sortedTraces.length) }} مرحله</span>
          </div>

          <div v-if="sortedTraces.length === 0" class="timeline-empty">
            هنوز گام یا پیگیری‌ای برای این مأموریت ثبت نشده است.
          </div>

          <ol v-else class="timeline-list">
            <li
              v-for="(trace, idx) in sortedTraces"
              :key="trace.id"
              :class="[
                'timeline-item',
                `tone-${getTraceStageMeta(trace.missionStatus).tone}`,
                { 'is-current': idx === sortedTraces.length - 1 },
              ]"
            >
              <div class="timeline-rail">
                <span class="timeline-dot">{{ fa(idx + 1) }}</span>
                <span v-if="idx < sortedTraces.length - 1" class="timeline-line" />
              </div>

              <div class="timeline-card">
                <div class="timeline-card-top">
                  <span :class="['stage-pill', `tone-${getTraceStageMeta(trace.missionStatus).tone}`]">
                    {{ getTraceStageMeta(trace.missionStatus).label }}
                  </span>
                  <span class="trace-datetime" dir="ltr">
                    {{ formatTraceDateTime(trace.createAt) }}
                  </span>
                </div>

                <p v-if="trace.desc" class="trace-desc">{{ trace.desc }}</p>

                <div v-if="trace.userCreatedName" class="trace-actor">
                  <User class="icon-xxs" />
                  <span>ثبت توسط: {{ trace.userCreatedName }}</span>
                </div>
              </div>
            </li>
          </ol>
        </div>

        <div class="dialog-footer">
          <button
            type="button"
            :class="['toggle-status-btn', mission.status === 'done' ? 'btn-reactivate' : 'btn-complete']"
            @click="toggleStatus"
            data-testid="toggle-mission-status-btn"
          >
            <CheckCircle2 v-if="mission.status !== 'done'" class="icon-xs" />
            <Clock v-else class="icon-xs" />
            <span>{{ mission.status === 'done' ? 'تغییر به در حال انجام' : 'تکمیل و ثبت خاتمه مأموریت' }}</span>
          </button>
          <button
            type="button"
            class="close-action-btn"
            @click="emit('update:modelValue', false)"
          >
            بستن
          </button>
        </div>
      </div>
    </div>
  </q-dialog>
</template>

<style scoped lang="scss">
.mission-detail-card {
  width: 100%;
  max-width: 40rem;
  max-height: 90vh;
  background-color: var(--card);
  color: var(--foreground);
  border-radius: var(--radius-xl);
  overflow: hidden;
  box-shadow: 0 20px 45px rgba(0, 0, 0, 0.25);
  display: flex;
  flex-direction: column;
}

.dialog-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  padding: 1.25rem 1.5rem;
  background-color: var(--muted);
  border-bottom: 1px solid var(--border);
}

.header-tag {
  font-size: 0.6875rem;
  font-weight: 700;
  color: var(--primary);
  background-color: oklch(from var(--primary) l c h / 12%);
  padding: 0.125rem 0.5rem;
  border-radius: 9999px;
  display: inline-block;
  margin-bottom: 0.25rem;
}

.dialog-title {
  font-size: 1.125rem;
  font-weight: 700;
  margin: 0;
}

.close-btn {
  background: none;
  border: none;
  color: var(--muted-foreground);
  cursor: pointer;
}

.dialog-body {
  padding: 1.25rem 1.5rem;
  display: flex;
  flex-direction: column;
  gap: 1.25rem;
  overflow-y: auto;
}

.detail-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 0.75rem;
  background-color: var(--background);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  padding: 1rem;
}

.col-span-2 {
  grid-column: span 2;
}

.detail-item {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.detail-label {
  font-size: 0.6875rem;
  color: var(--muted-foreground);
  font-weight: 600;
}

.detail-val {
  font-size: 0.8125rem;
}

.font-bold {
  font-weight: 700;
}

.status-badge {
  display: inline-flex;
  width: fit-content;
  border-radius: 9999px;
  padding: 0.125rem 0.5rem;
  font-size: 0.6875rem;
  font-weight: 700;

  &.is-done {
    background-color: rgba(16, 185, 129, 0.15);
    color: #059669;
  }
  &.is-active {
    background-color: rgba(245, 158, 11, 0.18);
    color: #d97706;
  }
}

.notes-box {
  background-color: oklch(from var(--primary) l c h / 8%);
  border: 1px solid oklch(from var(--primary) l c h / 20%);
  border-radius: var(--radius-md);
  padding: 0.75rem 1rem;
}

.notes-title {
  display: block;
  font-size: 0.6875rem;
  font-weight: 700;
  color: var(--primary);
  margin-bottom: 0.25rem;
}

.notes-text {
  font-size: 0.75rem;
  line-height: 1.6;
  margin: 0;
}

.dialog-footer {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.toggle-status-btn {
  flex: 1;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 0.375rem;
  height: 2.5rem;
  border-radius: var(--radius-md);
  border: none;
  font-weight: 600;
  font-size: 0.8125rem;
  cursor: pointer;
  transition: opacity 0.15s ease;

  &.btn-complete {
    background-color: var(--success);
    color: #ffffff;
  }

  &.btn-reactivate {
    background-color: var(--warning);
    color: #ffffff;
  }
}

.close-action-btn {
  height: 2.5rem;
  padding: 0 1.25rem;
  border-radius: var(--radius-md);
  border: 1px solid var(--border);
  background: none;
  color: var(--foreground);
  cursor: pointer;
}

.icon-sm {
  width: 1.125rem;
  height: 1.125rem;
}

.icon-xs {
  width: 0.875rem;
  height: 0.875rem;
}

.icon-xxs {
  width: 0.75rem;
  height: 0.75rem;
}

.inline-icon {
  display: inline-block;
  margin-inline-end: 0.2rem;
}

.text-primary {
  color: var(--primary);
}

.text-muted {
  color: var(--muted-foreground);
}

.timeline-section {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  background-color: var(--background);
  border: 1px solid var(--border);
  border-radius: var(--radius-lg);
  padding: 0.875rem 1rem;
}

.timeline-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
}

.timeline-title-wrap {
  display: flex;
  align-items: center;
  gap: 0.4rem;
}

.timeline-title {
  font-size: 0.8125rem;
  font-weight: 700;
  color: var(--foreground);
}

.timeline-count-badge {
  font-size: 0.7rem;
  font-weight: 700;
  color: var(--primary);
  background-color: oklch(from var(--primary) l c h / 12%);
  padding: 0.125rem 0.5rem;
  border-radius: 9999px;
}

.timeline-empty {
  font-size: 0.78rem;
  color: var(--muted-foreground);
  text-align: center;
  padding: 0.75rem 0;
}

.timeline-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
}

.timeline-item {
  display: flex;
  align-items: stretch;
  gap: 0.75rem;
}

.timeline-rail {
  display: flex;
  flex-direction: column;
  align-items: center;
  flex-shrink: 0;
  width: 1.5rem;
}

.timeline-dot {
  width: 1.5rem;
  height: 1.5rem;
  border-radius: 9999px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 0.7rem;
  font-weight: 700;
  color: #ffffff;
  background-color: #64748b;
  flex-shrink: 0;
}

.timeline-item.tone-blue .timeline-dot { background-color: #2563eb; }
.timeline-item.tone-amber .timeline-dot { background-color: #d97706; }
.timeline-item.tone-orange .timeline-dot { background-color: #ea580c; }
.timeline-item.tone-red .timeline-dot { background-color: #dc2626; }
.timeline-item.tone-green .timeline-dot { background-color: #16a34a; }
.timeline-item.tone-slate .timeline-dot { background-color: #64748b; }

.timeline-item.is-current .timeline-dot {
  box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.18);
}

.timeline-line {
  width: 2px;
  flex: 1;
  min-height: 0.75rem;
  background-color: var(--border);
  margin: 0.2rem 0;
}

.timeline-card {
  flex: 1;
  min-width: 0;
  background-color: var(--card);
  border: 1px solid var(--border);
  border-radius: var(--radius-md);
  padding: 0.6rem 0.75rem;
  margin-bottom: 0.625rem;
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.timeline-item:last-child .timeline-card {
  margin-bottom: 0;
}

.timeline-item.is-current .timeline-card {
  border-color: var(--primary);
}

.timeline-card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 0.4rem;
}

.stage-pill {
  font-size: 0.72rem;
  font-weight: 700;
  padding: 0.125rem 0.5rem;
  border-radius: 9999px;

  &.tone-blue { background-color: rgba(37, 99, 235, 0.12); color: #1d4ed8; }
  &.tone-amber { background-color: rgba(217, 119, 6, 0.14); color: #b45309; }
  &.tone-orange { background-color: rgba(234, 88, 12, 0.14); color: #c2410c; }
  &.tone-red { background-color: rgba(220, 38, 38, 0.12); color: #b91c1c; }
  &.tone-green { background-color: rgba(22, 163, 74, 0.12); color: #15803d; }
  &.tone-slate { background-color: rgba(100, 116, 139, 0.12); color: #475569; }
}

.trace-datetime {
  font-size: 0.72rem;
  color: var(--muted-foreground);
  font-variant-numeric: tabular-nums;
}

.trace-desc {
  margin: 0;
  font-size: 0.78rem;
  line-height: 1.5;
  color: var(--foreground);
}

.trace-actor {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  font-size: 0.72rem;
  color: var(--muted-foreground);
}
</style>
