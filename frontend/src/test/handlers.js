// Zadani lažni odgovori koje koriste sve komponente

import { http, HttpResponse } from 'msw'

export const plovila = [
  { idplovila: 1, nazivplovila: 'Morska Vila', model: 'Oceanis 40.1', godinaproizvodnje: 2022,
    kapacitet: 8, brojkabina: 3, brojlezajeva: 6, dnevnacijenanajma: 1200, idluke: 1, idtipaplovila: 1, idproizvodaca: 1 },
]

export const luke = [{ idluke: 1, nazivluke: 'ACI marina Split', mjesto: 'Split', latituda: 43.5, longituda: 16.43 }]

export const handlers = [
  http.get('/api/plovilo', () => HttpResponse.json(plovila)),
  http.get('/api/luka', () => HttpResponse.json(luke)),
  http.get('/api/plovilo/tipplovila', () => HttpResponse.json([{ idtipaplovila: 1, nazivtipaplovila: 'Jedrilica' }])),
  http.get('/api/auth/me', () => new HttpResponse(null, { status: 401 })), // zadano: neprijavljen
]