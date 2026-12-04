<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useQuasar } from 'quasar';
import { useUnitsStore } from 'src/stores/units';
import { useSessionStore } from 'src/stores/session';
import PageHeader from 'src/components/gov/PageHeader.vue';
import FollowupAssignmentTable from 'src/components/assignments/FollowupAssignmentTable.vue';
import FollowupAssignDrawer, { type EditingFollowupAssignment } from 'src/components/assignments/FollowupAssignDrawer.vue';
import type { FollowupBatchAssignmentInput, Unit } from 'src/types/asnaf';

const router = useRouter();
const $q = useQuasar();
const unitsStore = useUnitsStore();
const sessionStore = useSessionStore();

const userName = computed(() => sessionStore.session?.name || 'مدیر اتاق اصناف');

const selectedUnitIds = ref<number[]>([]);
const isAssignModalOpen = ref(false);
const assignActionType = ref<'warning_72h' | 'seal_execution'>('warning_72h');
const editingAssignment = ref<EditingFollowupAssignment | null>(null);

onMounted(() => {
  void Promise.allSettled([unitsStore.fetchUnits(), unitsStore.fetchMissions()]);
});

function handleOpenAssignModal(defaultAction: 'warning_72h' | 'seal_execution'): void {
  editingAssignment.value = null;
  assignActionType.value = defaultAction;
  isAssignModalOpen.value = true;
}

function handleOpenEditModal(u: Unit): void {
  const relatedMission = unitsStore.missions.find(
    (m) =>
      (u.missionId && (m.backendId === u.missionId || String(m.id) === u.missionId)) ||
      (u.backendId && m.shopId && m.shopId === u.backendId),
  );
  const missionId = relatedMission?.backendId || u.missionId;
  if (!missionId) {
    $q.notify({
      type: 'warning',
      message: 'شناسه مأموریت فعال برای ویرایش یافت نشد.',
      position: 'top',
    });
    return;
  }

  const isSealAction = ['seal_ordered', 'readySeal', 'seal_requested', 'amaken_secondary', 'warning_2'].includes(u.status);
  editingAssignment.value = {
    missionId,
    unitId: u.id,
    inspectorBaseProfileId: relatedMission?.inspectorBaseProfileId || u.inspectorBaseProfileId,
    inspectorName: relatedMission?.inspector || u.inspector || '',
    actionType: isSealAction ? 'seal_execution' : 'warning_72h',
    notes: relatedMission?.notes || '',
  };
  assignActionType.value = editingAssignment.value.actionType;
  isAssignModalOpen.value = true;
}

async function handleEditSubmit(payload: {
  missionId: string;
  inspectorBaseProfileId: string;
  inspectorName: string;
  actionType: 'warning_72h' | 'seal_execution';
  priority: 'normal' | 'high' | 'urgent';
  orderNo?: string | undefined;
  notes?: string | undefined;
}): Promise<void> {
  try {
    await unitsStore.updateFollowupAssignmentAsync(payload.missionId, {
      inspectorBaseProfileId: payload.inspectorBaseProfileId,
      actionType: payload.actionType,
      orderNo: payload.orderNo,
      notes: payload.notes,
    });
    await Promise.allSettled([unitsStore.fetchUnits(), unitsStore.fetchMissions()]);
    $q.notify({
      type: 'positive',
      message: `تخصیص مأموریت برای بازرس ${payload.inspectorName} با موفقیت ویرایش شد.`,
      position: 'top',
      timeout: 3000,
    });
    editingAssignment.value = null;
  } catch (err: any) {
    $q.notify({
      type: 'negative',
      message: err?.message || 'خطا در ویرایش تخصیص مأموریت',
      position: 'top',
    });
  }
}

async function handleBatchSubmit(payload: FollowupBatchAssignmentInput): Promise<void> {
  const actionLabel = payload.actionType === 'warning_72h' ? 'اخطار ۷۲ ساعته' : 'پلمپ';
  try {
    const targetShopIds = payload.targetUnitIds
      .map((uId) => unitsStore.units.find((item) => item.id === uId)?.backendId)
      .filter((id): id is string => Boolean(id && typeof id === 'string' && id.includes('-')));

    const inspectorId =
      payload.inspectorBaseProfileId ||
      (typeof payload.inspectorId === 'string' && payload.inspectorId.includes('-')
        ? payload.inspectorId
        : undefined);

    if (inspectorId && targetShopIds.length > 0) {
      await unitsStore.assignFollowupBatchAsync({
        inspectorBaseProfileId: inspectorId,
        actionType: payload.actionType,
        shopIds: targetShopIds,
        orderNo: payload.orderNo,
        notes: payload.notes,
      });
      await Promise.allSettled([unitsStore.fetchUnits(), unitsStore.fetchMissions()]);
    } else {
      unitsStore.assignFollowupBatch(payload, userName.value);
    }

    $q.notify({
      type: 'positive',
      message: `مأموریت‌های ${actionLabel} برای بازرس ${payload.inspectorName} با موفقیت در سامانه ثبت شد.`,
      position: 'top',
      timeout: 3500,
      actions: [
        {
          label: 'مشاهده کارتابل مأموریت‌ها',
          color: 'white',
          handler: () => {
            void router.push('/missions');
          },
        },
      ],
    });

    selectedUnitIds.value = [];
  } catch (err: any) {
    $q.notify({
      type: 'negative',
      message: err?.message || 'خطا در تخصیص گروهی مأموریت‌ها',
      position: 'top',
    });
  }
}
</script>

<template>
  <div class="page-container" data-testid="followup-assignment-page">
    <PageHeader
      title="تخصیص اخطار ۷۲ ساعته و پلمپ"
      subtitle="اعزام بازرسان اتاق اصناف جهت پیگیری اخطارهای قانونی ۷۲ ساعته و اجرای احکام پلمپ"
    />

    <FollowupAssignmentTable
      v-model:selected-unit-ids="selectedUnitIds"
      @open-assign-modal="handleOpenAssignModal"
      @edit-assignment="handleOpenEditModal"
    />

    <FollowupAssignDrawer
      v-model="isAssignModalOpen"
      :selected-unit-ids="selectedUnitIds"
      :action-type="assignActionType"
      :editing-assignment="editingAssignment"
      @submit="handleBatchSubmit"
      @update="handleEditSubmit"
    />
  </div>
</template>

<style scoped lang="scss">
.page-container {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 80rem;
  margin-inline: auto;
  width: 100%;
  padding-block: 1.25rem;
  padding-inline: 1.5rem;
}
</style>
