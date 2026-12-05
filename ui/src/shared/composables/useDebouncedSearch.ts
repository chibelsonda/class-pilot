import { onScopeDispose, ref, watch, type Ref } from 'vue';

interface DebouncedSearchOptions {
  delay?: number;
  onSearch?: (search: string) => void;
}

interface DebouncedSearch {
  searchInput: Ref<string>;
  search: Ref<string>;
  resetSearch: () => void;
}

export function useDebouncedSearch(options: DebouncedSearchOptions = {}): DebouncedSearch {
  const searchInput = ref('');
  const search = ref('');
  const delay = Math.max(0, options.delay ?? 300);
  let timer: ReturnType<typeof setTimeout> | null = null;

  function cancelPendingSearch(): void {
    if (timer === null) return;
    clearTimeout(timer);
    timer = null;
  }

  watch(
    searchInput,
    (value) => {
      cancelPendingSearch();
      timer = setTimeout(() => {
        timer = null;
        const nextSearch = value.trim();
        if (nextSearch === search.value) return;
        options.onSearch?.(nextSearch);
        search.value = nextSearch;
      }, delay);
    },
    { flush: 'sync' },
  );

  function resetSearch(): void {
    cancelPendingSearch();
    searchInput.value = '';
    cancelPendingSearch();
    search.value = '';
  }

  onScopeDispose(cancelPendingSearch);

  return { searchInput, search, resetSearch };
}
