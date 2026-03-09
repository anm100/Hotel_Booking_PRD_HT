import type {
  AvailabilityResponse,
  BookingResponse,
  CreateBookingRequest,
  LoginResponse,
  UpdateBookingRequest
} from './types';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000';
let token = '';

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(options.headers ?? {})
    }
  });

  if (!response.ok) {
    const body = await response.text();
    throw new Error(body || `Request failed with ${response.status}`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

export async function loginAsDemo(): Promise<void> {
  const response = await request<LoginResponse>('/api/auth/login', {
    method: 'POST',
    body: JSON.stringify({ username: 'admin', password: 'admin123' })
  });
  token = response.token;
}

export async function getAvailability(checkIn: string, checkOut: string): Promise<AvailabilityResponse[]> {
  return request<AvailabilityResponse[]>(`/api/rooms/availability?checkin=${checkIn}&checkout=${checkOut}`);
}

export async function createBooking(payload: CreateBookingRequest): Promise<BookingResponse> {
  return request<BookingResponse>('/api/bookings', {
    method: 'POST',
    body: JSON.stringify(payload)
  });
}

export async function getBooking(id: number): Promise<BookingResponse> {
  return request<BookingResponse>(`/api/bookings/${id}`);
}

export async function updateBooking(id: number, payload: UpdateBookingRequest): Promise<BookingResponse> {
  return request<BookingResponse>(`/api/bookings/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload)
  });
}

export async function cancelBooking(id: number): Promise<void> {
  await request<void>(`/api/bookings/${id}`, {
    method: 'DELETE'
  });
}

export async function getGuestBookings(id: number): Promise<BookingResponse[]> {
  return request<BookingResponse[]>(`/api/guests/${id}/bookings`);
}
