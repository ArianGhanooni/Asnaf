<script setup lang="ts">
defineProps<{
  trackingCode?: string | undefined;
}>();
</script>

<template>
  <div class="simba-banner" role="status">
    <span>دارای سابقه ثبت‌شده در سامانه سیمبا</span>
    <span v-if="trackingCode" class="simba-code"> · کد رهگیری: {{ trackingCode }}</span>
  </div>
</template>

<style scoped lang="scss">
.simba-banner {
  border-radius: var(--radius-sm);
  background-color: oklch(from var(--destructive) l c h / 12%);
  color: var(--destructive);
  padding: 0.5rem 0.75rem;
  font-size: 0.75rem;
  font-weight: 600;
}

.simba-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
}
</style>
