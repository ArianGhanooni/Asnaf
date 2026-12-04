<script setup lang="ts">
import ConstantsManagementTab from 'src/components/settings/ConstantsManagementTab.vue';
</script>

<template>
  <div class="constants-page" data-testid="constants-page">
    <ConstantsManagementTab />
  </div>
</template>

<style scoped lang="scss">
.constants-page {
  width: 100%;
  max-width: 80rem;
  margin: 0 auto;
}
</style>
