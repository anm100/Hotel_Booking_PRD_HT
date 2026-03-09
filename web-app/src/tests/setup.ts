import '@testing-library/jest-dom';

global.fetch = vi.fn(async () =>
  new Response(JSON.stringify({ token: 'test-token', expiresAt: '2026-01-01T00:00:00Z', userId: '1' }), {
    status: 200,
    headers: { 'Content-Type': 'application/json' }
  })
) as unknown as typeof fetch;
