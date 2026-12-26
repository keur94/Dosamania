/**
 * Normalizes text for flexible search by trimming, lowercasing,
 * and removing spaces, underscores, and hyphens/dashes.
 */
export function normalizeSearchText(value: string | null | undefined): string {
  if (!value) return '';
  return value.trim().toLowerCase().replace(/[\s_-]+/g, '');
}

/**
 * Returns true when the normalized query is empty or matches any normalized field.
 */
export function matchesNormalizedSearch(
  query: string | null | undefined,
  ...fields: (string | null | undefined)[]
): boolean {
  const normalizedQuery = normalizeSearchText(query);
  if (!normalizedQuery) return true;
  return fields.some(field => normalizeSearchText(field).includes(normalizedQuery));
}
