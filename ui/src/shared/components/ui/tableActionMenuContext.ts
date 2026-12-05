import type { InjectionKey } from 'vue';

export interface TableActionMenuContext {
  close: () => void;
}

export const tableActionMenuContextKey: InjectionKey<TableActionMenuContext> = Symbol(
  'table-action-menu-context',
);
