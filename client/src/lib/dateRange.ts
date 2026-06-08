/** Helpers for the date-range filters. Inputs are local yyyy-MM-dd strings (from
 *  <input type="date">); outputs are UTC ISO strings for the API query params. */

function pad(n: number): string {
  return n.toString().padStart(2, "0");
}

export function toLocalDateInput(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function today(): string {
  return toLocalDateInput(new Date());
}

export function daysAgo(n: number): string {
  const d = new Date();
  d.setDate(d.getDate() - n);
  return toLocalDateInput(d);
}

export function startOfDayIso(localDate: string): string {
  return new Date(`${localDate}T00:00:00`).toISOString();
}

export function endOfDayIso(localDate: string): string {
  return new Date(`${localDate}T23:59:59.999`).toISOString();
}
