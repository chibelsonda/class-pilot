import 'vue-router';

declare module 'vue-router' {
  interface RouteMeta {
    allowedRoles?: string[];
    contentWidth?: 'standard' | 'wide';
    guestOnly?: boolean;
    platformAdmin?: boolean;
    requiresAuth?: boolean;
  }
}
