<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useQuasar } from 'quasar';
import { useConstantsStore } from 'src/stores/constants';
import ConstantNodeModal from 'src/components/settings/ConstantNodeModal.vue';
import type { ConstantDTO, ConstantTreeNode } from 'src/types/constants';
import { Layers, Plus, RefreshCw, Search, Edit2, Trash2, FolderPlus, Folder, Tag, Hash, AlertTriangle, Calendar } from 'lucide-vue-next';

const $q = useQuasar();
const constantsStore = useConstantsStore();

const filterText = ref('');
const isModalOpen = ref(false);
const modalMode = ref<'create-root' | 'create-child' | 'edit'>('create-root');
const activeParent = ref<ConstantDTO | null>(null);
const activeEdit = ref<ConstantDTO | null>(null);

onMounted(() => {
  if (constantsStore.rootConstants.length === 0) {
    void constantsStore.fetchRoots();
  }
});

function handleLazyLoad({ key, done, fail }: { node: ConstantTreeNode; key: string; done: (children: ConstantTreeNode[]) => void; fail: () => void; }): void {
  constantsStore.fetchChildren(key).then(done).catch(fail);
}

function openModal(mode: 'create-root' | 'create-child' | 'edit', node: ConstantDTO | null = null): void {
  modalMode.value = mode;
  activeParent.value = mode === 'create-child' ? node : null;
  activeEdit.value = mode === 'edit' ? node : null;
  isModalOpen.value = true;
}

function confirmDelete(nodeDto: ConstantDTO): void {
  $q.dialog({
    title: 'تأیید حذف ثابت پایه',
    message: `آیا از حذف «${nodeDto.title}» اطمینان دارید؟`,
    cancel: { label: 'انصراف', flat: true },
    ok: { label: 'حذف شود', color: 'negative' },
    persistent: true,
  }).onOk(() => {
    constantsStore.deleteConstant(nodeDto.id)
      .then(() => { $q.notify({ type: 'positive', message: `ثابت «${nodeDto.title}» حذف شد.` }); })
      .catch((err: unknown) => { $q.notify({ type: 'negative', message: err instanceof Error ? err.message : 'خطا در حذف' }); });
  });
}

const selected = computed(() => constantsStore.selectedNode);
</script>

<template>
  <div class="constants-tab-container" data-testid="constants-management-tab">
    <!-- Action Bar -->
    <div class="actions-bar">
      <div class="search-box">
        <Search class="search-icon" />
        <input v-model="filterText" type="text" placeholder="جست‌وجو در ثوابت..." class="search-input" />
      </div>

      <div class="btn-group">
        <button type="button" class="btn-action btn-refresh" :disabled="constantsStore.loading" title="بارگذاری مجدد" @click="constantsStore.fetchRoots()">
          <RefreshCw :class="['w-4 h-4', { 'animate-spin': constantsStore.loading }]" />
          <span>تازه‌سازی</span>
        </button>

        <button type="button" class="btn-action btn-primary" @click="openModal('create-root')">
          <Plus class="w-4 h-4 ml-1" />
          <span>ثبت ریشه جدید</span>
        </button>
      </div>
    </div>

    <div class="tree-layout">
      <!-- Tree Browser -->
      <div class="tree-card">
        <div class="card-header">
          <div class="flex items-center gap-2">
            <Layers class="w-4 h-4 text-primary" />
            <span class="font-bold text-sm">ساختار درختی ثوابت</span>
          </div>
        </div>

        <div v-if="constantsStore.loading && constantsStore.treeNodes.length === 0" class="state-box">
          <q-spinner color="primary" size="32px" />
          <span class="text-xs mt-2 text-muted">در حال دریافت...</span>
        </div>

        <div
          v-else-if="!constantsStore.loading && constantsStore.treeNodes.length === 0"
          class="state-box"
          data-testid="constants-empty-state"
        >
          <FolderPlus class="w-12 h-12 text-muted mb-3" />
          <h4 class="text-base font-bold text-foreground mb-1">تعریف پایه‌ای ثبت نشده است</h4>
          <p class="text-xs text-muted mb-4 text-center">جهت شروع، اولین ریشه را ایجاد کنید.</p>
          <button type="button" class="btn-action btn-primary" @click="openModal('create-root')">
            <Plus class="w-4 h-4 ml-1" />
            <span>ایجاد اولین ریشه</span>
          </button>
        </div>

        <div v-else class="tree-wrapper">
          <q-tree
            :nodes="constantsStore.treeNodes"
            node-key="id"
            label-key="label"
            children-key="children"
            :filter="filterText"
            default-expand-all
            class="asnaf-tree"
            @lazy-load="handleLazyLoad"
          >
            <template #default-header="prop">
              <div
                :class="['tree-node-item', { 'is-selected': selected?.id === prop.node.id }]"
                @click.stop="constantsStore.selectNode(prop.node.data)"
              >
                <Folder class="node-icon" />
                <span class="node-title">{{ prop.node.label }}</span>
                <span v-if="prop.node.data.disabled" class="badge-disabled">غیرفعال</span>

                <div class="node-actions" @click.stop>
                  <button type="button" class="node-btn" title="افزودن فرزند" @click="openModal('create-child', prop.node.data)">
                    <Plus class="w-3.5 h-3.5 text-emerald-500" />
                  </button>
                  <button type="button" class="node-btn" title="ویرایش" @click="openModal('edit', prop.node.data)">
                    <Edit2 class="w-3.5 h-3.5 text-blue-500" />
                  </button>
                  <button type="button" class="node-btn" title="حذف" @click="confirmDelete(prop.node.data)">
                    <Trash2 class="w-3.5 h-3.5 text-rose-500" />
                  </button>
                </div>
              </div>
            </template>
          </q-tree>
        </div>
      </div>

      <!-- Detail Inspector Card -->
      <div class="detail-card">
        <div class="card-header">
          <div class="flex items-center gap-2">
            <Tag class="w-4 h-4 text-emerald-500" />
            <span class="font-bold text-sm">مشخصات گره انتخابی</span>
          </div>
        </div>

        <div v-if="selected" class="detail-content">
          <div class="detail-title-box">
            <h4 class="text-base font-bold text-foreground">{{ selected.title }}</h4>
            <span :class="['status-chip', selected.disabled ? 'is-disabled' : 'is-active']">
              {{ selected.disabled ? 'غیرفعال' : 'فعال' }}
            </span>
          </div>

          <div class="detail-grid">
            <div class="detail-cell">
              <span class="cell-label"><Hash class="w-3.5 h-3.5" /> شناسه (GUID):</span>
              <span class="cell-value font-mono text-xs dir-ltr select-all">{{ selected.id }}</span>
            </div>
            <div class="detail-cell">
              <span class="cell-label"><Tag class="w-3.5 h-3.5" /> مقدار سیستمی:</span>
              <span class="cell-value font-mono dir-ltr">{{ selected.constantValue || '—' }}</span>
            </div>
            <div class="detail-cell">
              <span class="cell-label"><AlertTriangle class="w-3.5 h-3.5" /> اولویت:</span>
              <span class="cell-value">{{ selected.priority ?? 0 }}</span>
            </div>
            <div class="detail-cell">
              <span class="cell-label"><Calendar class="w-3.5 h-3.5" /> والد:</span>
              <span class="cell-value font-mono text-xs dir-ltr">{{ selected.parentId || 'ریشه اصلی' }}</span>
            </div>
          </div>

          <div v-if="selected.desc" class="desc-box">
            <span class="cell-label mb-1">توضیحات:</span>
            <p class="text-xs text-muted">{{ selected.desc }}</p>
          </div>

          <div class="detail-actions">
            <button type="button" class="btn-sub btn-add-child" @click="openModal('create-child', selected)">
              <Plus class="w-4 h-4 ml-1" />
              <span>افزودن زیرشاخه</span>
            </button>
            <button type="button" class="btn-sub btn-edit" @click="openModal('edit', selected)">
              <Edit2 class="w-4 h-4 ml-1" />
              <span>ویرایش مشخصات</span>
            </button>
          </div>
        </div>

        <div v-else class="state-box">
          <Layers class="w-10 h-10 text-muted mb-2" />
          <p class="text-xs text-muted text-center">یک گره را از درخت انتخاب کنید.</p>
        </div>
      </div>
    </div>

    <!-- Modal Dialog -->
    <ConstantNodeModal
      v-model="isModalOpen"
      :mode="modalMode"
      :parent-node="activeParent"
      :edit-node="activeEdit"
    />
  </div>
</template>

<style scoped>
.constants-tab-container{display:flex;flex-direction:column;gap:1.25rem;color:var(--foreground)}
.actions-bar{display:flex;align-items:center;justify-content:space-between;gap:1rem;flex-wrap:wrap}
.search-box{position:relative;flex:1;max-width:380px}
.search-icon{position:absolute;top:50%;right:0.75rem;transform:translateY(-50%);width:1rem;height:1rem;color:var(--muted-foreground)}
.search-input{width:100%;padding:0.5rem 2.25rem 0.5rem 0.75rem;border-radius:var(--radius-md,0.5rem);font-size:0.8125rem;border:1px solid var(--border);background-color:var(--background);color:var(--foreground);outline:none}
.search-input:focus{border-color:var(--primary)}
.search-input::placeholder{color:var(--muted-foreground)}
.btn-group{display:flex;align-items:center;gap:0.5rem}
.btn-action{display:flex;align-items:center;padding:0.5rem 0.875rem;border-radius:var(--radius-md,0.5rem);font-size:0.8125rem;font-weight:600;cursor:pointer}
.btn-refresh,.btn-edit{border:1px solid var(--border);background-color:var(--card);color:var(--foreground)}
.btn-refresh:hover:not(:disabled),.btn-edit:hover{background-color:var(--muted)}
.btn-primary{border:none;background-color:var(--primary);color:var(--primary-foreground)}
.tree-layout{display:grid;grid-template-columns:1.35fr 1fr;gap:1.25rem}
@media (max-width:900px){.tree-layout{grid-template-columns:1fr}}
.tree-card,.detail-card{background-color:var(--card);border:1px solid var(--border);color:var(--foreground);border-radius:var(--radius-lg,0.75rem);overflow:hidden;display:flex;flex-direction:column;min-height:460px}
.card-header{display:flex;align-items:center;justify-content:space-between;padding:0.75rem 1rem;border-bottom:1px solid var(--border);background-color:var(--muted);color:var(--foreground)}
.state-box{display:flex;flex-direction:column;align-items:center;justify-content:center;flex:1;padding:2rem;color:var(--foreground)}
.tree-wrapper{padding:0.75rem;overflow-y:auto;max-height:520px;direction:rtl}

/* RTL QTree Architecture */
.asnaf-tree{direction:rtl;text-align:right;color:var(--foreground)}
.asnaf-tree :deep(.q-tree__node){padding:0!important;position:relative}
.asnaf-tree :deep(.q-tree__node--parent){padding-left:0!important;padding-right:0!important}
.asnaf-tree :deep(.q-tree__node-header){padding:0.25rem 0.5rem;border-radius:var(--radius-sm,0.375rem);margin-top:2px}
.asnaf-tree :deep(.q-tree__node-header:hover){background-color:var(--muted)}
.asnaf-tree :deep(.q-tree__node--child > .q-tree__node-header){padding-left:0.5rem!important;padding-right:0.5rem!important}
.asnaf-tree :deep(.q-tree__children){padding-left:0!important;padding-right:24px!important;position:relative}
.asnaf-tree :deep(.q-tree__node:after){content:'';position:absolute;top:-3px;bottom:0;width:2px;left:auto!important;right:-13px!important;border-right:1px solid var(--border)!important;border-left:none!important}
.asnaf-tree :deep(.q-tree__node:last-child:after){display:none!important}
.asnaf-tree :deep(.q-tree__node-header:before),
.asnaf-tree :deep(.q-tree__node--parent > .q-tree__node-header:before),
.asnaf-tree :deep(.q-tree__node--child > .q-tree__node-header:before){content:'';position:absolute;top:-3px;bottom:50%;left:auto!important;right:-13px!important;width:12px!important;border-right:1px solid var(--border)!important;border-bottom:1px solid var(--border)!important;border-left:none!important}
.asnaf-tree :deep(.q-tree__node-body:after),
.asnaf-tree :deep(.q-tree__node--parent > .q-tree__node-collapsible > .q-tree__node-body:after){display:none!important;left:auto!important;border-left:none!important}
.asnaf-tree :deep(> .q-tree__node:after),
.asnaf-tree :deep(> .q-tree__node > .q-tree__node-header:before),
.asnaf-tree :deep(> .q-tree__node--child > .q-tree__node-header:before){display:none!important}
.asnaf-tree :deep(.q-tree__arrow){margin-right:0!important;margin-left:6px!important;color:var(--muted-foreground);transform:rotate(180deg)}
.asnaf-tree :deep(.q-tree__arrow--rotate){transform:rotate(90deg)!important}

.tree-node-item{display:flex;align-items:center;gap:0.5rem;width:100%;cursor:pointer;padding:0.25rem 0;color:var(--foreground)}
.tree-node-item.is-selected{color:var(--primary);font-weight:700}
.node-icon{width:1rem;height:1rem;color:var(--primary);flex-shrink:0}
.node-title{font-size:0.8125rem;font-weight:600;color:var(--foreground)}
.badge-value{font-size:0.6875rem;padding:0.125rem 0.375rem;border-radius:0.25rem;background-color:var(--muted);color:var(--muted-foreground);border:1px solid var(--border);font-family:monospace}
.badge-disabled{font-size:0.6875rem;padding:0.125rem 0.375rem;border-radius:0.25rem;background-color:var(--destructive-bg,rgba(239,68,68,0.15));color:var(--destructive)}
.node-actions{display:none;align-items:center;gap:0.25rem;margin-inline-start:auto}
.tree-node-item:hover .node-actions{display:flex}
.node-btn{padding:0.25rem;background:transparent;border:none;cursor:pointer;border-radius:var(--radius-sm,0.25rem)}
.node-btn:hover{background-color:var(--muted)}
.detail-content{padding:1.125rem;display:flex;flex-direction:column;gap:0.875rem;color:var(--foreground)}
.detail-title-box{display:flex;align-items:center;justify-content:space-between;padding-bottom:0.625rem;border-bottom:1px dashed var(--border)}
.status-chip{font-size:0.75rem;font-weight:600;padding:0.125rem 0.5rem;border-radius:9999px}
.status-chip.is-active{background-color:var(--success-bg,rgba(16,185,129,0.15));color:var(--success)}
.status-chip.is-disabled{background-color:var(--destructive-bg,rgba(239,68,68,0.15));color:var(--destructive)}
.detail-grid{display:flex;flex-direction:column;gap:0.5rem}
.detail-cell,.desc-box{border-radius:var(--radius-sm,0.375rem);background-color:var(--background);border:1px solid var(--border);color:var(--foreground)}
.detail-cell{display:flex;justify-content:space-between;align-items:center;font-size:0.8125rem;padding:0.375rem 0.5rem}
.cell-label{display:flex;align-items:center;gap:0.375rem;color:var(--muted-foreground)}
.cell-value{font-weight:600;color:var(--foreground)}
.desc-box{padding:0.5rem}
.detail-actions{display:flex;flex-direction:column;gap:0.5rem;margin-top:0.25rem}
.btn-sub{display:flex;align-items:center;justify-content:center;padding:0.5rem;border-radius:var(--radius-md,0.5rem);font-size:0.8125rem;font-weight:600;cursor:pointer}
.btn-add-child{border:1px dashed var(--primary);background-color:rgba(59,130,246,0.08);color:var(--primary)}
.btn-add-child:hover{background-color:rgba(59,130,246,0.16)}
</style>
