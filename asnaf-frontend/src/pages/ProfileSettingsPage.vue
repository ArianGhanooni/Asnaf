<script setup lang="ts">
import ProfileInfoCard from 'src/components/profile/ProfileInfoCard.vue';
import ProfilePasswordCard from 'src/components/profile/ProfilePasswordCard.vue';
</script>

<template>
  <div class="profile-page-container" data-testid="profile-settings-page">
    <!-- Header -->
    <div class="profile-header">
      <div class="title-wrap">
        <h1 class="page-title">پروفایل و تنظیمات کاربری</h1>
      </div>
    </div>

    <!-- Vertical Stack (Single Column) -->
    <div class="profile-cards-stack">
      <ProfileInfoCard />
      <ProfilePasswordCard />
    </div>
  </div>
</template>

<style scoped lang="scss">
.profile-page-container {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  max-width: 64rem;
  margin: 0 auto;
  width: 100%;
}

.profile-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
}

.title-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.page-title {
  font-size: 1.45rem;
  font-weight: 800;
  color: var(--foreground);
  margin: 0;
}

/* Vertical Stack */
.profile-cards-stack {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}
</style>
