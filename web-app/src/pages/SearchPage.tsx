import { FormEvent, useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createBooking, getAvailability, loginAsDemo } from '../api/client';
import type { AvailabilityResponse } from '../api/types';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';

export function SearchPage() {
  const { t } = useTranslation();
  const [checkIn, setCheckIn] = useState('2026-03-01');
  const [checkOut, setCheckOut] = useState('2026-03-02');
  const [rooms, setRooms] = useState<AvailabilityResponse[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    loginAsDemo().catch(() => {
      setError(t('common.authError'));
    });
  }, [t]);

  async function onSearch(event: FormEvent) {
    event.preventDefault();
    setError('');
    setSuccess('');

    if (checkOut <= checkIn) {
      setError(t('search.dateValidation'));
      return;
    }

    setLoading(true);
    try {
      const data = await getAvailability(checkIn, checkOut);
      setRooms(data);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setLoading(false);
    }
  }

  async function bookRoom(roomId: number) {
    setError('');
    setSuccess('');
    try {
      const booking = await createBooking({ guestId: 1, roomId, checkIn, checkOut });
      setSuccess(`${t('search.bookingSuccess')} #${booking.id}`);
    } catch (err) {
      setError((err as Error).message);
    }
  }

  return (
    <section>
      <h2>{t('search.title')}</h2>
      <form className="card" onSubmit={onSearch}>
        <label>
          {t('search.checkIn')}
          <input type="date" value={checkIn} onChange={(e) => setCheckIn(e.target.value)} />
        </label>
        <label>
          {t('search.checkOut')}
          <input type="date" value={checkOut} onChange={(e) => setCheckOut(e.target.value)} />
        </label>
        <button type="submit">{t('search.submit')}</button>
      </form>

      {loading && <LoadingState />}
      {error && <ErrorState message={error} />}
      {success && <p className="state success">{success}</p>}

      <div className="grid">
        {rooms.map((room) => (
          <article className="card" key={room.roomId}>
            <h3>
              {room.roomType} - #{room.roomNumber}
            </h3>
            <p>${room.pricePerNight} / night</p>
            <p>{room.isAvailable ? t('search.available') : t('search.unavailable')}</p>
            <button disabled={!room.isAvailable} onClick={() => bookRoom(room.roomId)}>
              {t('search.bookNow')}
            </button>
          </article>
        ))}
      </div>
    </section>
  );
}
