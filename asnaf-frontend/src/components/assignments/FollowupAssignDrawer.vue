<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import { useUnitsStore } from 'src/stores/units';
import InspectorSelectDropdown from 'src/components/assignments/InspectorSelectDropdown.vue';
import AutoCompleteSelect from 'src/components/common/AutoCompleteSelect.vue';
import type { FollowupBatchAssignmentInput, InspectorAssignmentItem } from 'src/types/asnaf';
import { X, Send, AlertTriangle, Lock } from 'lucide-vue-next';

export interface EditingFollowupAssignment {
  readonly missionId: string;
  readonly unitId: number;
  readonly inspectorBaseProfileId?: string | undefined;
  readonly inspectorName?: string | undefined;
  readonly actionType: 'warning_72h' | 'seal_execution';
  readonly orderNo?: string | undefined;
  readonly notes?: string | undefined;
}

interface Props {
  readonly modelValue: boolean;
  readonly selectedUnitIds: number[];
  readonly actionType: 'warning_72h' | 'seal_execution';
  readonly editingAssignment?: EditingFollowupAssignment | null | undefined;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:modelValue', value: boolean): void;
  (e: 'submit', payload: FollowupBatchAssignmentInput): void;
  (
    e: 'update',
    payload: {
      missionId: string;
      inspectorBaseProfileId: string;
      inspectorName: string;
      actionType: 'warning_72h' | 'seal_execution';
      priority: 'normal' | 'high' | 'urgent';
      orderNo?: string | undefined;
      notes?: string | undefined;
    },
  ): void;
}>();

const unitsStore = useUnitsStore();

const selectedInspectorName = ref('');
const selectedInspectorMeta = ref<InspectorAssignmentItem | null>(null);
const localActionType = ref<'warning_72h' | 'seal_execution'>(props.actionType);
const priority = ref<'normal' | 'high' | 'urgent'>('high');
const orderNo = ref('');
const notes = ref('');
const isSubmitting = ref(false);

const isEditMode = computed(() => Boolean(props.editingAssignment?.missionId));

watch(
  () => [props.modelValue, props.editingAssignment, props.actionType] as const,
  ([open, editing, act]) => {
    if (!open) return;
    if (editing) {
      localActionType.value = editing.actionType;
      selectedInspectorName.value = editing.inspectorName || '';
      selectedInspectorMeta.value = editing.inspectorBaseProfileId
        ? ({ id: editing.inspectorBaseProfileId, fullName: editing.inspectorName || '' } as unknown as InspectorAssignmentItem)
        : null;
      orderNo.value = editing.orderNo || '';
      notes.value = editing.notes || '';
    } else {
      localActionType.value = act;
      selectedInspectorName.value = '';
      selectedInspectorMeta.value = null;
      orderNo.value = '';
      notes.value = '';
    }
  },
  { immediate: true },
);

const selectedUnits = computed(() => {
  const ids = props.editingAssignment ? [props.editingAssignment.unitId] : props.selectedUnitIds;
  return unitsStore.units.filter((u) => ids.includes(u.id));
});

function handleInspectorSelect(ins: InspectorAssignmentItem): void {
  selectedInspectorMeta.value = ins;
}

function close(): void {
  emit('update:modelValue', false);
}

function handleSubmit(): void {
  if (!selectedInspectorName.value) return;
  if (isEditMode.value && props.editingAssignment) {
    const inspectorProfileId = String(
      selectedInspectorMeta.value?.id || props.editingAssignment.inspectorBaseProfileId || '',
    );
    if (!inspectorProfileId) return;
    isSubmitting.value = true;
    emit('update', {
      missionId: props.editingAssignment.missionId,
      inspectorBaseProfileId: inspectorProfileId,
      inspectorName: selectedInspectorName.value,
      actionType: localActionType.value,
      priority: priority.value,
      orderNo: orderNo.value.trim() || undefined,
      notes: notes.value.trim() || undefined,
    });
    isSubmitting.value = false;
    close();
    return;
  }

  if (props.selectedUnitIds.length === 0) return;
  isSubmitting.value = true;
  emit('submit', {
    inspectorId: selectedInspectorMeta.value?.id ?? 0,
    inspectorBaseProfileId: String(selectedInspectorMeta.value?.id || ''),
    inspectorName: selectedInspectorName.value,
    actionType: localActionType.value,
    targetUnitIds: [...props.selectedUnitIds],
    priority: priority.value,
    orderNo: orderNo.value.trim() || undefined,
    notes: notes.value.trim(),
  });
  isSubmitting.value = false;
  close();
}
</script>

<template>
  <div v-if="modelValue" class="modal-backdrop" @click="close" data-testid="followup-assign-modal">
    <div class="modal-content" @click.stop>
      <div class="modal-header">
        <div class="header-title-wrap">
          <div class="action-icon-badge" :class="localActionType === 'warning_72h' ? 'badge-warn' : 'badge-seal'">
            <AlertTriangle v-if="localActionType === 'warning_72h'" class="w-5 h-5 text-amber-500" />
            <Lock v-else class="w-5 h-5 text-red-500" />
          </div>
          <div>
            <h3 class="modal-title">
              {{
                isEditMode
                  ? 'ویرایش تخصیص مأموریت پیگیری'
                  : localActionType === 'warning_72h'
                    ? 'تخصیص مأموریت پیگیری اخطار ۷۲ ساعته'
                    : 'تخصیص مأموریت اجرای دستور پلمپ'
              }}
            </h3>
          </div>
        </div>

        <button type="button" class="close-btn" @click="close" data-testid="modal-close-btn">
          <X class="w-5 h-5" />
        </button>
      </div>

      <div class="modal-body">
        <div class="selected-units-box">
          <span class="box-label">واحدهای صنفی هدف مأموریت:</span>
          <div class="units-tags">
            <span v-for="u in selectedUnits" :key="u.id" class="unit-chip">
              {{ u.name }} ({{ u.region }})
            </span>
          </div>
        </div>

        <div class="form-group">
          <InspectorSelectDropdown
            v-model="selectedInspectorName"
            label="بازرس مسئول اتاق اصناف"
            role-filter="room"
            placeholder=""
            @select="handleInspectorSelect"
          />
        </div>

        <div class="form-group">
          <label class="field-label">فوریت مأموریت</label>
          <AutoCompleteSelect
            :model-value="priority"
            :options="[
              { label: 'عادی', value: 'normal' },
              { label: 'اولویت بالا', value: 'high' },
              { label: 'فوری و آنی', value: 'urgent' },
            ]"
            test-id="modal-priority-select"
            @update:model-value="(val) => { if (val) priority = String(val) as any; }"
          />
        </div>

        <div v-if="isEditMode" class="form-group">
          <label class="field-label">نوع اقدام مأموریت</label>
          <AutoCompleteSelect
            :model-value="localActionType"
            :options="[
              { label: 'ابلاغ و پیگیری اخطار ۷۲ ساعته', value: 'warning_72h' },
              { label: 'اجرای حکم پلمپ انتظامی', value: 'seal_execution' },
            ]"
            test-id="modal-action-type-select"
            @update:model-value="(val) => { if (val) localActionType = String(val) as 'warning_72h' | 'seal_execution'; }"
          />
        </div>

        <div class="form-group">
          <label class="field-label">شماره دستور / نامه (اختیاری)</label>
          <input v-model="orderNo" type="text" class="input-control" placeholder="شماره نامه یا دستور..." data-testid="modal-order-no-input" />
        </div>

        <div class="form-group">
          <label class="field-label">توضیحات</label>
          <input v-model="notes" type="text" class="input-control" placeholder="دستور اقدام برای بازرس..." data-testid="modal-notes-input" />
        </div>
      </div>

      <div class="modal-footer">
        <button type="button" class="cancel-btn" @click="close">انصراف</button>
        <button
          type="button"
          class="submit-btn"
          :disabled="!selectedInspectorName || isSubmitting"
          @click="handleSubmit"
          data-testid="modal-submit-btn"
        >
          <Send class="w-4 h-4 icon" />
          <span>{{ isEditMode ? 'ذخیره تغییرات تخصیص' : 'تایید و صدور مأموریت گروهی' }}</span>
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped lang="scss">
.modal-backdrop {
  position: fixed; inset: 0; background-color: rgba(15, 23, 42, 0.7);
  backdrop-filter: blur(4px); display: flex; align-items: center; justify-content: center;
  z-index: 1000; padding: 1rem;
}
.modal-content {
  width: 100%; max-width: 34rem; background-color: var(--card, #ffffff);
  border: 1px solid var(--border, #e2e8f0); border-radius: 1rem;
  box-shadow: 0 20px 25px -5px rgba(0, 0, 0, 0.3); overflow: hidden; display: flex; flex-direction: column;
}
.modal-header {
  display: flex; align-items: center; justify-content: space-between; padding: 1.125rem 1.25rem;
  border-block-end: 1px solid var(--border, #e2e8f0); background-color: var(--secondary, #f8fafc);
}
.header-title-wrap { display: flex; align-items: center; gap: 0.75rem; }
.action-icon-badge {
  display: flex; align-items: center; justify-content: center; width: 2.5rem; height: 2.5rem; border-radius: 0.625rem;
}
.badge-warn { background-color: rgba(245, 158, 11, 0.18); }
.badge-seal { background-color: rgba(239, 68, 68, 0.18); }
.modal-title { font-size: 0.9375rem; font-weight: 700; color: var(--foreground, #0f172a); margin: 0; }
.close-btn { background: transparent; border: none; color: var(--muted-foreground, #64748b); cursor: pointer; padding: 0.25rem; &:hover { color: var(--foreground, #0f172a); } }
.modal-body { padding: 1.25rem; display: flex; flex-direction: column; gap: 0.875rem; max-height: 70vh; overflow-y: auto; }
.selected-units-box { background-color: var(--secondary, #f1f5f9); border: 1px solid var(--border, #e2e8f0); padding: 0.625rem; border-radius: 0.5rem; }
.box-label { display: block; font-size: 0.75rem; font-weight: 600; color: var(--foreground, #475569); margin-block-end: 0.375rem; }
.units-tags { display: flex; flex-wrap: wrap; gap: 0.375rem; }
.unit-chip { font-size: 0.75rem; padding: 0.125rem 0.5rem; background-color: var(--card, #ffffff); border: 1px solid var(--border, #cbd5e1); border-radius: 0.25rem; color: var(--foreground, #1e293b); }
.form-group { display: flex; flex-direction: column; }
.field-label { font-size: 0.8125rem; font-weight: 600; color: var(--foreground, #334155); margin-block-end: 0.375rem; }
.input-control {
  width: 100%; height: 2.5rem; padding: 0.25rem 0.75rem; font-size: 0.8125rem;
  background-color: var(--card, #ffffff); color: var(--foreground, #0f172a);
  border: 1px solid var(--border, #cbd5e1); border-radius: 0.5rem; outline: none;
  &:focus { border-color: var(--primary, #2563eb); }
  option { background-color: var(--card, #ffffff); color: var(--foreground, #0f172a); }
}
.date-picker-wrap { position: relative; display: flex; align-items: center; }
.date-input { padding-inline-end: 2.5rem; }
.calendar-trigger-btn {
  position: absolute; inset-inline-end: 0.375rem; display: flex; align-items: center; justify-content: center;
  width: 1.875rem; height: 1.875rem; background-color: var(--secondary, #f1f5f9); border: 1px solid var(--border, #cbd5e1);
  border-radius: 0.375rem; color: var(--primary, #2563eb); cursor: pointer;
  &:hover { background-color: var(--primary, #2563eb); color: #ffffff; }
}
.grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; }
.modal-footer {
  display: flex; align-items: center; justify-content: flex-end; gap: 0.75rem; padding: 0.875rem 1.25rem;
  border-block-start: 1px solid var(--border, #e2e8f0); background-color: var(--secondary, #f8fafc);
}
.cancel-btn {
  padding: 0.5rem 1rem; font-size: 0.8125rem; font-weight: 600; color: var(--muted-foreground, #64748b);
  background: transparent; border: 1px solid var(--border, #cbd5e1); border-radius: 0.5rem; cursor: pointer;
  &:hover { background-color: var(--secondary, #e2e8f0); }
}
.submit-btn {
  display: inline-flex; align-items: center; gap: 0.375rem; padding: 0.5rem 1.25rem;
  font-size: 0.8125rem; font-weight: 600; color: #ffffff; background-color: var(--primary, #2563eb);
  border: none; border-radius: 0.5rem; cursor: pointer;
  &:hover:not(:disabled) { opacity: 0.9; }
  &:disabled { opacity: 0.5; cursor: not-allowed; }
}

body.body--dark {
  .modal-content { background-color: var(--card); border-color: var(--border); }
  .modal-header, .modal-footer { background-color: var(--secondary); border-color: var(--border); }
  .selected-units-box { background-color: var(--secondary); border-color: var(--border); }
  .unit-chip { background-color: var(--card); border-color: var(--border); color: var(--foreground); }
  .input-control { background-color: var(--secondary); border-color: var(--border); color: var(--foreground); }
  .cancel-btn { border-color: var(--border); }
}
</style>
