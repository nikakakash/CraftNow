/**
 * Legacy slot shape. Persisted as a JSON blob on the craftsman profile
 * (<see cref="CraftsmanProfile.availabilitySchedule"/>). Times are "HH:MM" strings.
 */
export interface AvailableSlot {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
}

/**
 * Relational slot shape. Served by <c>/api/v1/availability/craftsmen/{id}</c>
 * and backed by the CraftsmanAvailability table. Times are minutes-since-midnight.
 */
export interface AvailabilitySlotDto {
  id: string;
  dayOfWeek: number;
  startMinutes: number;
  endMinutes: number;
}

export interface AvailabilitySlotInput {
  dayOfWeek: number;
  startMinutes: number;
  endMinutes: number;
}

export interface SetAvailabilityRequest {
  slots: AvailabilitySlotInput[];
}

export interface TimeOffDto {
  id: string;
  startsAt: string;
  endsAt: string;
  reason?: string | null;
}

export interface CreateTimeOffRequest {
  startsAt: string;
  endsAt: string;
  reason?: string;
}
