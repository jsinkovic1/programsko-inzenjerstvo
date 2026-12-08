import { describe, expect, test } from 'vitest'
import Vessel from './Vessel.js'

describe('Vessel (model)', () => {
  test('FE-02: konstruktor iz odgovora API-ja puni svojstva koja koriste kartice', () => {
    // Arrange: odgovor GET /api/plovilo/{id}; svako polje ima drukčiju vrijednost,
    // da se uhvati i zamjena dvaju polja
    const izApija = {
      idplovila: 1, nazivplovila: 'Morska Vila', godinaproizvodnje: 2022, kapacitet: 8,
      brojkabina: 3, brojlezajeva: 6, model: 'Oceanis 40.1', dnevnacijenanajma: 1234.5,
      idluke: 4, idtipaplovila: 5, idproizvodaca: 7,
    }

    // Act
    const plovilo = new Vessel(izApija)

    // Assert: nazivi svojstava koje čitaju CardSmall i karta (Map.jsx)
    expect(plovilo).toMatchObject({
      id: 1, name: 'Morska Vila', yearofproduction: 2022, capacity: 8, rooms: 3, beds: 6,
      model: 'Oceanis 40.1', dailycost: 1234.5, harborId: 4, typeId: 5, manufacturerId: 7,
    })
  })
})
