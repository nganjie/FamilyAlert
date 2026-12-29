export interface PageMeta {
  offset: number;
  limit: number;
  total: number;
}

export interface Page<T> {
  meta: PageMeta;
  data: T[];
}
