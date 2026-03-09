import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getGuestBookings } from '../api/client';
import type { BookingResponse } from '../api/types';
import { LoadingState } from '../components/LoadingState';
import { ErrorState } from '../components/ErrorState';
import { useTranslation } from 'react-i18next';

export function GuestDashboardPage() {
  const { id } = useParams();
  const { t } = useTranslation();
  const [bookings, setBookings] = useState<BookingResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!id) return;

    getGuestBookings(Number(id))
      .then((data) => setBookings(data))
      .catch((err) => setError((err as Error).message))
      .finally(() => setLoading(false));
  }, [id]);

  if (loading) return <LoadingState />;
  if (error) return <ErrorState message={error} />;

  return (
    <section>
      <h2>{t('guest.title')} #{id}</h2>
      {bookings.length === 0 ? (
        <p className="state">{t('guest.empty')}</p>
      ) : (
        <div className="grid">
          {bookings.map((booking) => (
            <article key={booking.id} className="card">
              <p>#{booking.id}</p>
              <p>
                {booking.checkIn.slice(0, 10)} - {booking.checkOut.slice(0, 10)}
              </p>
              <p>{booking.status}</p>
              <Link to={`/booking/${booking.id}`}>{t('guest.viewBooking')}</Link>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
