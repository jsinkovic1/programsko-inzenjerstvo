INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('ACI marina Split', 'Split', 43.502501, 16.431667);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('Marina Zadar', 'Zadar', 44.119271, 15.228667);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('ACI marina Pula', 'Pula', 44.873358, 13.845584);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('D-Marin Mandalina', 'Šibenik', 43.719829, 15.901428);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('ACI marina Trogir', 'Trogir', 43.513547, 16.249246);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('ACI marina Rovinj', 'Rovinj', 45.075640, 13.637026);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('Marina Kornati', 'Biograd na Moru', 43.940968, 15.442710);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('D-Marin Dalmacija', 'Sukošan', 44.053889, 15.300278);
INSERT INTO LUKA(nazivluke, mjesto, latituda, longituda) VALUES('ACI marina Šimuni', 'Šimuni', 44.470800, 14.955129);

INSERT INTO TIPPLOVILA(nazivTipaPlovila) VALUES('Jedrilica');
INSERT INTO TIPPLOVILA(nazivTipaPlovila) VALUES('Motorna jahta');
INSERT INTO TIPPLOVILA(nazivTipaPlovila) VALUES('Katamaran');
INSERT INTO TIPPLOVILA(nazivTipaPlovila) VALUES('Gliser');
INSERT INTO TIPPLOVILA(nazivTipaPlovila) VALUES('Gulet');

INSERT INTO PROIZVODAC (nazivproizvodaca)
VALUES
    ('Beneteau'),
    ('Jeanneau'),
    ('Bavaria Yachts'),
    ('Lagoon'),
    ('Sea Ray'),
    ('Bali Catamarans'),
    ('Dufour Yachts'),
    ('Axopar');

INSERT INTO OPREMA (nazivopreme, cijenanajma)
VALUES
    ('SUP daska', 25.00),
    ('Oprema za ronjenje', 15.00),
    ('Pomoćni čamac', 50.00),
    ('Vanjski motor za pomoćni čamac', 20.00),
    ('Roštilj', 30.00),
    ('Wi-Fi router', 10.00),
    ('Skije za vodu', 40.00),
    ('Wakeboard', 35.00),
    ('Vodootporna torba', 5.00),
    ('Ribolovna oprema', 20.00);

INSERT INTO USLUGA (nazivusluge, cijenausluge, potrebnaSpecijalnost)
VALUES
    ('Najam skipera', 200.00, 'SKIPER'),
    ('Završno čišćenje', 100.00, 'ČISTAČ'),
    ('Catering na plovilu', 150.00, 'KUHAR'),
    ('Transfer do marine', 50.00, NULL),
    ('Instruktor jedrenja', 180.00, 'SKIPER');

INSERT INTO PLOVILO
    (nazivplovila, godinaproizvodnje, kapacitet, brojkabina,
     brojlezajeva, model, dnevnaCijenaNajma,
     idluke, idtipaplovila, idproizvodaca)
VALUES
    ('Morska Vila', 2022, 8, 3, 6, 'Oceanis 40.1', 1200.00, 6, 1, 1),
    ('Jadranski San', 2021, 10, 4, 8, 'Sun Odyssey 440', 3800.00, 2, 1, 2),
    ('Blue Horizon', 2023, 5, 2, 3, 'Bavaria C42', 350.00, 3, 1, 3),
    ('Adriatic Pearl', 2022, 12, 4, 10, 'Lagoon 42', 5500.00, 4, 3, 4),
    ('Sea Breeze', 2020, 6, 2, 4, 'Sea Ray Sundancer 320', 2500.00, 5, 2, 5),
    ('Santolina', 2024, 10, 5, 10, 'Bali 4.2', 600.00, 1, 3, 6),
    ('Paris', 2019, 8, 3, 6, 'Dufour 390', 2900.00, 7, 1, 7),
    ('Fast Wave', 2023, 6, 0, 0, 'Axopar 28', 280.00, 9, 4, 8),
    ('Plen-Ki-Moon', 2021, 8, 3, 6, 'Oceanis 38.1', 300.00, 2, 1, 1),
    ('Blue Lagoon', 2024, 9, 4, 9, 'Lagoon 40', 3000.00, 4, 3, 4),
    ('Ban Josip Šokčević', 2023, 10, 5, 9, 'Bali 4.2', 450.00, 7, 3, 6),
    ('Kaja', 2022, 8, 4, 8, 'Dufour 430', 3500.00, 5, 1, 7),
    ('Dr. Franjo Tuđman', 2021, 6, 3, 6, 'Axopar 37', 2800.00, 8, 4, 8),
    ('Kljunovati Čudnaš', 2020, 10, 5, 10, 'Lagoon 50', 6000.00, 3, 3, 4),
    ('Sunny', 2019, 8, 4, 8, 'Bavaria C45', 4000.00, 8, 1, 3),
    ('Adriatic Star', 2024, 12, 6, 12, 'Lagoon 52', 7000.00, 1, 3, 4),
    ('M. P. Tompson', 2023, 10, 5, 10, 'Bali 4.5', 6500.00, 6, 3, 6),
    ('Mr. Fih', 2022, 8, 4, 8, 'Dufour 430', 3500.00, 5, 1, 7),
    ('Mikula Mali', 2021, 6, 3, 6, 'Axopar 37', 2800.00, 9, 4, 8);

INSERT INTO FOTOGRAFIJA (url, glavnaSlika, idPlovila)
VALUES
    ('/uploads/plovila/morska-vila-glavna.jpg', TRUE, 1),
    ('/uploads/plovila/morska-vila-druga.webp', FALSE, 1),
    ('/uploads/plovila/morska-vila-treca.webp', FALSE, 1),
    ('/uploads/plovila/jadranski-san-glavna.webp', TRUE, 2),
    ('/uploads/plovila/jadranski-san-druga.webp', FALSE, 2),
    ('/uploads/plovila/jadranski-san-treca.webp', FALSE, 2),
    ('/uploads/plovila/jadranski-san-cetvrta.webp', FALSE, 2),
    ('/uploads/plovila/blue-horizon-glavna.jpg', TRUE, 3),
    ('/uploads/plovila/blue-horizon-druga.webp', FALSE, 3),
    ('/uploads/plovila/blue-horizon-treca.webp', FALSE, 3),
    ('/uploads/plovila/blue-horizon-cetvrta.webp', FALSE, 3),
    ('/uploads/plovila/adriatic-pearl-glavna.webp', TRUE, 4),
    ('/uploads/plovila/adriatic-pearl-druga.webp', FALSE, 4),
    ('/uploads/plovila/adriatic-pearl-treca.webp', FALSE, 4),
    ('/uploads/plovila/sea-breeze-glavna.webp', TRUE, 5),
    ('/uploads/plovila/sea-breeze-druga.webp', FALSE, 5),
    ('/uploads/plovila/santolina-glavna.jpg', TRUE, 6),
    ('/uploads/plovila/santolina-druga.jpg', FALSE, 6),
    ('/uploads/plovila/santolina-treca.jpg', FALSE, 6),
    ('/uploads/plovila/paris-glavna.webp', TRUE, 7),
    ('/uploads/plovila/paris-druga.webp', FALSE, 7),
    ('/uploads/plovila/paris-treca.webp', FALSE, 7),
    ('/uploads/plovila/fast-wave-glavna.webp', TRUE, 8),
    ('/uploads/plovila/fast-wave-druga.webp', FALSE, 8),
    ('/uploads/plovila/fast-wave-treca.webp', FALSE, 8),
    ('/uploads/plovila/fast-wave-cetvrta.webp', FALSE, 8),
    ('/uploads/plovila/plen-ki-moon-glavna.webp', TRUE, 9),
    ('/uploads/plovila/plen-ki-moon-druga.webp', FALSE, 9),
    ('/uploads/plovila/plen-ki-moon-treca.webp', FALSE, 9),
    ('/uploads/plovila/blue-lagoon-glavna.webp', TRUE, 10),
    ('/uploads/plovila/blue-lagoon-druga.webp', FALSE, 10),
    ('/uploads/plovila/blue-lagoon-treca.webp', FALSE, 10),
    ('/uploads/plovila/ban-josip-sokcevic-glavna.webp', TRUE, 11),
    ('/uploads/plovila/ban-josip-sokcevic-druga.webp', FALSE, 11),
    ('/uploads/plovila/bam-josip-sokcevic-treca.webp', FALSE, 11),
    ('/uploads/plovila/ban-josip-sokcevic-cetvrta.webp', FALSE, 11),
    ('/uploads/plovila/ban-josip-sokcevic-peta.webp', FALSE, 11),
    ('/uploads/plovila/kaja-glavna.webp', TRUE, 12),
    ('/uploads/plovila/kaja-druga.webp', FALSE, 12),
    ('/uploads/plovila/kaja-treca.webp', FALSE, 12),
    ('/uploads/plovila/kaja-cetvrta.webp', FALSE, 12),
    ('/uploads/plovila/kaja-peta.webp', FALSE, 12),
    ('/uploads/plovila/tudman-glavna.webp', TRUE, 13),
    ('/uploads/plovila/tudman-druga.webp', FALSE, 13),
    ('/uploads/plovila/tudman-treca.webp', FALSE, 13),
    ('/uploads/plovila/kljunovati-cudnas-glavna.webp', TRUE, 14),
    ('/uploads/plovila/kljunovati-cudnas-druga.webp', FALSE, 14),
    ('/uploads/plovila/kljunovati-cudnas-treca.webp', FALSE, 14),
    ('/uploads/plovila/sunny-glavna.webp', TRUE, 15),
    ('/uploads/plovila/sunny-druga.webp', FALSE, 15),
    ('/uploads/plovila/sunny-treca.webp', FALSE, 15),
    ('/uploads/plovila/sunny-cetvrta.webp', FALSE, 15),
    ('/uploads/plovila/sunny-peta.webp', FALSE, 15),
    ('/uploads/plovila/adriatic-star-glavna.jpg', TRUE, 16),
    ('/uploads/plovila/adriatic-star-druga.webp', FALSE, 16),
    ('/uploads/plovila/adriatic-star-treca.webp', FALSE, 16),
    ('/uploads/plovila/adriatic-star-cetvrta.webp', FALSE, 16),
    ('/uploads/plovila/adriatic-star-peta.webp', FALSE, 16),
    ('/uploads/plovila/m-p-tompson-glavna.webp', TRUE, 17),
    ('/uploads/plovila/m-p-tompson-druga.webp', FALSE, 17),
    ('/uploads/plovila/m-p-tompson-treca.webp', FALSE, 17),
    ('/uploads/plovila/m-p-tompson-cetvrta.webp', FALSE, 17),
    ('/uploads/plovila/mr-fih-glavna.webp', TRUE, 18),
    ('/uploads/plovila/mr-fih-druga.webp', FALSE, 18),
    ('/uploads/plovila/mr-fih-treca.webp', FALSE, 18),
    ('/uploads/plovila/mr-fih-cetvrta.webp', FALSE, 18),
    ('/uploads/plovila/mr-fih-peta.webp', FALSE, 18),
    ('/uploads/plovila/mikula-mali-glavna.webp', TRUE, 19),
    ('/uploads/plovila/mikula-mali-druga.webp', FALSE, 19),
    ('/uploads/plovila/mikula-mali-treca.webp', FALSE, 19),
    ('/uploads/plovila/mikula-mali-cetvrta.webp', FALSE, 19);

INSERT INTO IMAOPREMU(idPlovila, idOpreme)
VALUES
    (1, 2), (1, 3), (1, 4), (1, 9),
    (2, 5), (2, 6),
    (3, 1),
    (4, 2), (4, 5), (4, 10),
    (5, 3), (5, 4), (5, 5), (5, 7), (5, 8),
    (6, 1), (6, 9),
    (8, 9),
    (10, 10),
    (11, 1), (11, 3), (11, 6),
    (12, 2), (12, 6), (12, 9),
    (13, 7), (13, 8), (13, 9),
    (14, 1), (14, 3), (14, 4), (14, 5),
    (15, 2), (15, 6), (15, 10),
    (16, 1), (16, 3), (16, 4), (16, 5), (16, 6),
    (17, 1), (17, 2), (17, 5), (17, 10),
    (18, 1), (18, 2), (18, 6),
    (19, 7), (19, 8), (19, 9);

INSERT INTO KORISNIK (googlesubject, ime, prezime, mail, aktivan, uloga)
VALUES
    ('108234719560382174956', 'Budimir', 'Bundeva', 'budomudo@gmail.com', TRUE, 'KORISNIK'),
    ('115672093841265907318', 'Wilhelm', 'Keitel', 'wilhelm.keitel@gmail.com', TRUE, 'VODITELJ'),
    ('102947365182047593621', 'Ante', 'Herceg', 'ante.herceg@gmail.com', TRUE, 'MEHANIČAR'),
    ('117503826491730258164', 'Milivoj', 'Čoban', 'milivoj.coban@gmail.com', TRUE, 'KORISNIK'),
    ('110293847561029384756', 'Miroslav', 'Klošarić', 'miroslav.klosaric@gmail.com', TRUE, 'ČISTAČ'),
    ('104861930275518640297', 'Mujo', 'Hadžihafizbegović', 'mujo.hadzihafizbegovic@gmail.com', TRUE, 'ADMINISTRATOR'),
    ('109725148306942817530', 'Sabaheta', 'Hadžimuratšahinpašić', 'sabaheta.hadzimuratsahinpasic@gmail.com', TRUE, 'KORISNIK'),
    ('116048293715604382971', 'Jasna', 'Bjelanović', 'jasna.bjelanovic@gmail.com', TRUE, 'KUHAR'),
    ('101583670924871356408', 'Ivana', 'Kovačević', 'ivana.kovacevic@gmail.com', TRUE, 'KORISNIK'),
    ('113976401852369720485', 'Marko', 'Marković', 'marko.markovic@gmail.com', TRUE, 'SKIPER');

INSERT INTO TERMIN (vrijemeOd, vrijemeDo, status, idPlovila)
VALUES
    ('2026-05-01 08:00:00', '2026-05-05 18:00:00', 'NEDOSTUPAN TERMIN', 1),
    ('2026-05-10 08:00:00', '2026-05-14 18:00:00', 'NEDOSTUPAN TERMIN', 4),
    ('2026-06-13 17:00:00', '2026-06-20 17:00:00', 'POTVRDENA', 3),
    ('2026-06-20 17:00:00', '2026-06-27 17:00:00', 'POTVRDENA', 6),
    ('2026-07-04 17:00:00', '2026-07-11 17:00:00', 'ZAHTJEV', 11),
    ('2026-07-18 09:00:00', '2026-07-21 09:00:00', 'ZAVRSENA', 8),
    ('2026-08-01 17:00:00', '2026-08-08 17:00:00', 'POTVRDENA', 15),
    ('2026-08-15 17:00:00', '2026-08-22 17:00:00', 'OTKAZANA', 17);

INSERT INTO NEDOSTUPNITERMIN (idTermina, opis)
VALUES
    (1, 'Redovni godišnji servis motora'),
    (2, 'Zamjena jedara i provjera sigurnosne opreme');

INSERT INTO REZERVACIJA (idTermina, iznos, poslanaObavijest, brojOsoba, datumKreiranja)
VALUES
    (3, 2600.00, TRUE, 4, '2026-04-10'),
    (4, 4560.00, TRUE, 8, '2026-04-18'),
    (5, 3430.00, FALSE, 9, '2026-05-02'),
    (6, 875.00, TRUE, 5, '2026-05-12'),
    (7, 28300.00, TRUE, 7, '2026-05-20'),
    (8, 45550.00, FALSE, 10, '2026-05-25');

INSERT INTO KORISNIK_REZERVACIJA (idTermina, idKorisnika)
VALUES
    (3, 1), (3, 5),
    (4, 4), (4, 10), (4, 5),
    (5, 7), (5, 8), (5, 5),
    (6, 9),
    (7, 1), (7, 10), (7, 5),
    (8, 4);

INSERT INTO IMADODATNUOPREMU (idOpreme, idTermina, kolicinaOpreme, cijenaDodatneOpreme)
VALUES
    (1, 3, 2, 50.00),
    (2, 4, 4, 60.00),
    (5, 5, 1, 30.00),
    (8, 6, 1, 35.00);

INSERT INTO IMADODATNEUSLUGE (idUsluge, idTermina, cijenaDodatneUsluge)
VALUES
    (2, 3, 100.00),
    (1, 4, 200.00),
    (2, 4, 100.00),
    (2, 5, 100.00),
    (3, 5, 150.00),
    (1, 7, 200.00),
    (2, 7, 100.00),
    (4, 8, 50.00);