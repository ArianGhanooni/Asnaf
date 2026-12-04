<script setup lang="ts">
import RolesPermissionsMatrixCard from 'src/components/settings/RolesPermissionsMatrixCard.vue';
</script>

<template>
  <div class="roles-matrix-page" data-testid="roles-matrix-page">
    <RolesPermissionsMatrixCard />
  </div>
</template>

<style scoped lang="scss">
.roles-matrix-page {
  width: 100%;
  max-width: 80rem;
  margin: 0 auto;
}
</style>
