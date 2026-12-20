import { describe, expect, test } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { http, HttpResponse } from 'msw'
import { addMonths, format, setDate } from 'date-fns'
import { hr } from 'date-fns/locale'
import { server } from '../test/server.js'
import { plovila } from '../test/handlers.js'
import Details from './Details.jsx'

// Dva plovila u dvije luke; najveća cijena 3450 → gornja granica klizača 3500 (zaokruženo na stotice)
const morskaVila = { ...plovila[0], idplovila: 1, nazivplovila: 'Morska Vila', dnevnacijenanajma: 1200, idluke: 1 }
const plavaLaguna = { ...plovila[0], idplovila: 2, nazivplovila: 'Plava Laguna', dnevnacijenanajma: 3450, idluke: 2 }
const luke = [
  { idluke: 1, nazivluke: 'ACI marina Split', mjesto: 'Split', latituda: 43.5, longituda: 16.43 },
  { idluke: 2, nazivluke: 'Marina Zadar', mjesto: 'Zadar', latituda: 44.1, longituda: 15.2 },
]

function pripremiApi() {
  server.use(
    http.get('/api/plovilo', () => HttpResponse.json([morskaVila, plavaLaguna])),
    http.get('/api/luka', () => HttpResponse.json(luke)),
  )
}

const poljeCijene = (container, naziv) => container.querySelector(`input[name="${naziv}"]`)
const kucica = (container, vrijednost) => container.querySelector(`input[type="checkbox"][value="${vrijednost}"]`)

describe('Details', () => {
  test('FE-13: prikazuje sva plovila s lukama, a raspon cijene je od 0 do najveće cijene zaokružene na stotice', async () => {
    // Arrange
    pripremiApi()

    // Act
    const { container } = render(<MemoryRouter><Details /></MemoryRouter>)

    // Assert: obje kartice s nazivima luka
    expect(await screen.findByText('Morska Vila')).toBeInTheDocument()
    expect(screen.getByText('Plava Laguna')).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'ACI marina Split' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Marina Zadar' })).toBeInTheDocument()

    // Assert: zadane vrijednosti polja cijene
    await waitFor(() => expect(poljeCijene(container, 'priceHigher')).toHaveValue(3500))
    expect(poljeCijene(container, 'priceLower')).toHaveValue(0)
  })

  test('FE-14: pretraga šalje odabrane kriterije, a „Poništi” vraća početno stanje', async () => {
    // Arrange: filtar bilježi tijelo zahtjeva i vraća samo Plavu Lagunu
    pripremiApi()
    let tijelo = null
    server.use(http.post('/api/Filter', async ({ request }) => {
      tijelo = await request.json()
      return HttpResponse.json([plavaLaguna])
    }))
    const korisnik = userEvent.setup()
    const { container } = render(<MemoryRouter><Details /></MemoryRouter>)
    await waitFor(() => expect(poljeCijene(container, 'priceHigher')).toHaveValue(3500))
    await waitFor(() => expect(kucica(container, 'Marina Zadar')).not.toBeNull())

    // Act: najniža cijena 500, najviša ostaje na maksimumu; vrsta Jedrilica; luka Marina Zadar
    await korisnik.clear(poljeCijene(container, 'priceLower'))
    await korisnik.type(poljeCijene(container, 'priceLower'), '500')
    await korisnik.click(kucica(container, 'Jedrilica'))
    await korisnik.click(kucica(container, 'Marina Zadar'))
    await korisnik.click(screen.getAllByRole('button', { name: 'Pretraži' })[0])

    // Assert: tijelo zahtjeva. Gornje granice na maksimumu šalju se kao broj (null samo kad je upisano
    // više od maksimuma), a donje granice na nuli kao null; luka se šalje kao ID, ne kao naziv.
    // Razdoblje nije odabrano, pa nijedno polje datuma ne smije imati vrijednost.
    await waitFor(() => expect(tijelo).not.toBeNull())
    const { startDate, endDate, timeFrom, timeTo, ...kriteriji } = tijelo
    expect([startDate, endDate, timeFrom, timeTo].every(datum => datum == null)).toBe(true)
    expect(kriteriji).toEqual({
      priceLower: 500, priceHigher: 3500, vesselTypes: ['Jedrilica'], harborIds: [2],
      capacityLower: 1, capacityHigher: 8,          // najveći kapacitet u katalogu: 8
      cabinNumberLower: null, cabinNumberHigher: 3, // najviše kabina: 3
      bedNumberLower: null, bedNumberHigher: 6,     // najviše ležajeva: 6
    })

    // Assert: prikazan je samo rezultat filtra
    await waitFor(() => expect(screen.queryByText('Morska Vila')).not.toBeInTheDocument())
    expect(screen.getByText('Plava Laguna')).toBeInTheDocument()

    // Act: poništi
    await korisnik.click(screen.getAllByRole('button', { name: 'Poništi' })[0])

    // Assert: polja na početnim vrijednostima, kućice odznačene, ponovno sva plovila
    expect(await screen.findByText('Morska Vila')).toBeInTheDocument()
    expect(poljeCijene(container, 'priceLower')).toHaveValue(0)
    expect(poljeCijene(container, 'priceHigher')).toHaveValue(3500)
    expect(kucica(container, 'Jedrilica')).not.toBeChecked()
    expect(kucica(container, 'Marina Zadar')).not.toBeChecked()
  })
})
