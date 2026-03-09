export type RoomType = 'Standard' | 'Deluxe' | 'Suite';
export type BookingStatus = 'Confirmed' | 'Cancelled';

export interface AvailabilityResponse {
  roomId: number;
  roomNumber: string;
  roomType: RoomType;
  pricePerNight: number;
  isAvailable: boolean;
}

export interface CreateBookingRequest {
  guestId: number;
  roomId: number;
  checkIn: string;
  checkOut: string;
}

export interface UpdateBookingRequest {
  checkIn?: string;
  checkOut?: string;
  status?: BookingStatus;
}

export interface BookingResponse {
  id: number;
  guestId: number;
  roomId: number;
  checkIn: string;
  checkOut: string;
  status: BookingStatus;
  totalAmount: number;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  userId: string;
}
