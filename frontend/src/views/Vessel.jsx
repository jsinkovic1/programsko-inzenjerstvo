import '../App.css'
import {useEffect, useState} from "react";
import { useParams } from 'react-router-dom';
import placeholder from "../assets/placeholder.svg";
import Header from "../components/Header.jsx";
import ImageGallery from 'react-image-gallery';
import 'react-image-gallery/styles/image-gallery.css';
import {FaMoneyBill, FaBed, FaDoorClosed, FaPeopleGroup, FaLocationDot, FaArrowDown} from "react-icons/fa6";
import {renderToString} from "react-dom/server";
import 'leaflet/dist/leaflet.css';
import "./Map.css"
import {MapContainer, TileLayer, Marker} from "react-leaflet";
import {DivIcon} from "leaflet/src/layer/index.js";
import { useNavigate, useSearchParams } from 'react-router-dom';
import Footer from '../components/Footer.jsx';
import {DayPicker} from "react-day-picker";
import {format, differenceInCalendarDays, parseISO} from "date-fns";
import {hr} from "date-fns/locale";
import "react-day-picker/style.css";

import { format } from "date-fns";
import ReservationModal from "../components/ReservationModal.jsx";

const defaultPosition = [44.08714036163615, 15.150380435125484] 
const images = [
  {
    original: placeholder,
    thumbnail: placeholder,
  },
  {
    original: placeholder,
    thumbnail: placeholder,
  },
  {
    original: placeholder,
    thumbnail: placeholder,
  },
  {
    original: placeholder,
    thumbnail: placeholder,
  },
  {
    original: placeholder,
    thumbnail: placeholder,
  },
];

const MyGallery = () => {
  return <ImageGallery
   items={images} 
   showPlayButton={false}
   showFullscreenButton={false}/>;
};

const DUMMY_OPREMA = [
    { idopreme: 1, nazivOpreme: "SUP daska", cijenaNajma: 20 },
    { idopreme: 2, nazivOpreme: "Kajak (dvosjed)", cijenaNajma: 25 },
    { idopreme: 3, nazivOpreme: "Oprema za snorkeling", cijenaNajma: 10 },
    { idopreme: 4, nazivOpreme: "Oprema za ronjenje", cijenaNajma: 50 },
    { idopreme: 5, nazivOpreme: "Ribolovni štapovi", cijenaNajma: 15 },
    { idopreme: 6, nazivOpreme: "Vanbrodski motor za gumenjak", cijenaNajma: 40 },
    { idopreme: 7, nazivOpreme: "Dječji prsluk", cijenaNajma: 5 },
    { idopreme: 8, nazivOpreme: "Prijenosni hladnjak", cijenaNajma: 12 },
];
const USE_DUMMY_OPREMA = false; // set to false when the backend works
const DUMMY_USLUGE = [
    { idusluge: 1, nazivusluge: "Čišćenje plovila", cijenausluge: 60 },
    { idusluge: 2, nazivusluge: "Skiper", cijenausluge: 100 },
    { idusluge: 3, nazivusluge: "Transfer s aerodroma", cijenausluge: 80 },
    { idusluge: 4, nazivusluge: "Dostava hrane i pića", cijenausluge: 45 },
    { idusluge: 5, nazivusluge: "Kuhar na brodu", cijenausluge: 120 },
    { idusluge: 6, nazivusluge: "Dnevni izlet s vodičem", cijenausluge: 90 },
];
const USE_DUMMY_USLUGE = false;
function Vessel() {
    const { id:boatId } = useParams();
    const boatUrl = `/api/plovilo/${boatId}`
    const [boat, setBoat] = useState(null)
    const [harbor, setHarbor] = useState(null);

    useEffect(() => {
        fetch(boatUrl).then(response => response.json()).then(data => {
            setBoat(data)
            if (data && data.idluke) {
                fetch(`/api/luka/`)
                .then(res => res.json())
                .then(harbors => {
                    const foundh = harbors.find(h => Number(h.idluke) === Number(data.idluke));
                    if (foundh) {
                        setHarbor(foundh);
                    }
                })
            }
        })
    }, [boatUrl])

    useEffect(() => {
        if (!harbor || !dateRange?.from || !dateRange?.to) {
            return;
        }
        const latituda = parseFloat(harbor.latituda);
        const longituda = parseFloat(harbor.longituda);
        const startDate = format(dateRange.from, "yyyy-MM-dd");
        const endDate = format(dateRange.to, "yyyy-MM-dd");

        if (Number.isNaN(latituda) || Number.isNaN(longituda) || startDate > endDate) {
            return;
        }

        const params = new URLSearchParams({
            latitude: String(latituda),
            longitude: String(longituda),
            start_date: startDate,
            end_date: endDate,
        });

        fetch(`/api/Weather/forecast?${params.toString()}`)
        .then(async (res) => {
            if (!res.ok) {
                const message = await res.text();
                throw new Error(message || `Prognoza trenutno nije dostupna (greška ${res.status}).`);
            }
            return res.json();
        })
    }, [boatUrl])

    },[])
    const navigate=useNavigate();
    const harborPosition = harbor ? [parseFloat(harbor.latituda), parseFloat(harbor.longituda)] : defaultPosition;

    const locationIcon = new DivIcon({
        className: "pin",
        html: renderToString(<FaLocationDot className="text-navy text-5xl -ml-6 -mt-12" />),
        iconSize: [0, 0],
        popupAnchor: [0, -35]
    });
    const handleReserve = async ({ from, to, people, quantities, mojeUsluge}) => {
        setIsCalendarOpen(false);
        console.log(quantities);
        const mojaoprema = (oprema ?? [])
            .filter(o => (quantities[o.idopreme] ?? 0) > 0)
            .map(o => ({ idopreme: o.idopreme, kolicinaopreme: quantities[o.idopreme] }));
        console.log(mojaoprema);
        console.log(mojeUsluge);
        try{
            const response = await fetch("/api/Reservation/makereservation",{
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body:JSON.stringify({
                        idplovila: Number(boatId),
                        brojosoba: people,
                        vrijemeod: `${format(from, "yyyy-MM-dd")}T00:00:00`,
                        vrijemedo: `${format(to, "yyyy-MM-dd")}T23:59:59`,
                        dodatnaoprema: mojaoprema,
                        dodatneusluge: mojeUsluge,
                    }),
            })
            const message = await response.text();
            console.log(response);
            setReservationMessage(
                response.ok ? message : `Rezervacija nije uspjela: ${message}`
            );
        }
        catch (error) {
            console.error("Greška rezervacije: ", error);
            setReservationMessage("Poslužitelj nije dostupan.");
        }
    };

    
    var boatInfo = (boat) => (
        <div className = "flex flex-col p-4 m-2 w-full md:w-3/4 mx-auto gap-4 rounded-xl">
            <div className = "flex flex-col md:flex-row justify-between p-4 m-2 w-full mx-auto gap-4 rounded-xl">
                {/*stupac #1*/}
                <div className = "flex flex-col items-center md:items-start justify-center flex-1 w-auto gap-4 text-navy">
                    {MyGallery()}
                </div>

                {/*stupac #2*/}

                <div className="flex flex-col justify-between flex-1 w-full gap-3 p-6 rounded-md border border-gray-100 ">
                    <div className="font-title text-navy">
                        <h2 className="text-2xl font-title font-bold text-navy">
                            {boat.nazivplovila}
                        </h2>
                        <h3 className="text-lg mb-2 text-navy">
                            {boat.model} ({boat.godinaproizvodnje})
                        </h3>
                        <div>
                            <br/>
                            <br/>
                            <div className={"flex flex-row items-center"}>
                                <FaMoneyBill className={"text-2xl"}/>
                                <span className={"text-lg pl-2"}> Cijena najma po danu: {boat.dnevnacijenanajma}€</span>
                            </div>
                            <div className={"flex flex-row items-center"}>
                                <FaPeopleGroup className={"text-2xl"}/>
                                <span className={"text-lg pl-2"}>Kapacitet: {boat.kapacitet} </span>
                            </div>
                            <div className={"flex flex-row items-center"}>
                                <FaBed className={"text-2xl"}/>
                                <span className={"text-lg pl-2"}> Broj ležajeva: {boat.brojlezajeva} </span>
                            </div>
                            <div className={"flex flex-row items-center"}>
                                <FaDoorClosed className={"text-2xl"}/>
                                <span className={"text-lg pl-2"}> Broj kabina: {boat.brojkabina} </span>
                            </div>
                        </div>
                    </div>
                    <button type='button' onClick={() => setIsCalendarOpen(true)} className = "fill-accent hover:bg-amber-400 hover:cursor-pointer text-white font-semibold rounded-md px-4 py-2 w-full md:w-auto mt-2">
                        Rezerviraj
                    </button>
                    {reservationMessage && <p role="status" className="text-navy">{reservationMessage}</p>}
                </div>
            </div> 

            <div className = "flex flex-col md:flex-row justify-between p-4 m-2 w-full mx-auto gap-4">
                <DayPicker
                mode = "range"
                selected = {dateRange}
                onSelect = {setDateRange}
                numberOfMonths = {2}
                disabled={{ before: new Date() }} //da nemre select prije danasnjeg datuma
                locale={hr}
                />
            </div> 
            <div>
                {dateRange?.from && dateRange?.to && (
    <div className="w-full max-w-4xl mx-auto mt-2 p-4 rounded-xl border border-gray-100">
        {forecastError ? (
            <p className="text-sm text-red-600">{forecastError}</p>
        ) : forecast.length > 0 ? (
            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3">
                {forecast.map((day) => (
                    <div
                        key={day.date}
                        className="p-3 rounded-lg border border-gray-200 flex flex-col gap-1 bg-white"
                    >
                        <div className="font-bold text-navy">
                            {format(parseISO(day.date), "EEE, dd.MM.yyyy.", { locale: hr })}
                        </div>
                        <div className="text-sm font-semibold text-gray-800">
                            {day.condition}
                        </div>
                        <div className="text-sm text-gray-700">
                            Temp: <strong>{day.tempMin}°C</strong> / <strong>{day.tempMax}°C</strong>
                        </div>
                        <div className="text-sm text-gray-700">
                            Vjetar: {day.windSpeedMax} km/h ({day.windDirection}°)
                        </div>
                        <div className="text-sm text-gray-700">
                            Oborine: {day.precipitationProbability}% ({day.rainSum} mm)
                        </div>
                    </div>
                ))}
            </div>
        ) : (
            <p className="text-sm text-gray-500">Učitavanje prognoze...</p>
        )}
    </div>
)}

            </div>

            <div className = "relative w-full h-[400px]">
                <MapContainer key={JSON.stringify(harborPosition)} id="map" className={"h-full"} center={harborPosition} zoom={13} scrollWheelZoom={true} zoomControl={false}>
                    <TileLayer
                        attribution='&copy; <a href="https://www.thunderforest.com/" target="_blank">Thunderforest</a> &copy; <a href="https://openmaptiles.org/" target="_blank">OpenMapTiles</a> &copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                        url="https://api.thunderforest.com/atlas/{z}/{x}/{y}.png?apikey=100a2a4b0a6a4f76846b12b31fc115ff"
                    />
                    {harbor && (
                        <Marker position={harborPosition} icon={locationIcon}>
                        </Marker>
                    )}
                    
                </MapContainer>
                <div className="absolute top-4 left-4 z-[1000]">
                    <button 
                    onClick={() => navigate('/map')}
                    className="fill-primary font-bold px-4 py-2 rounded-lg">
                        Prikaži na karti
                    </button>
                </div>
                
            </div>
        </div>
    )

    return (<>
    <Header/>
    <title>{boat ? `${boat.nazivplovila} | Charterly` : "Plovilo | Charterly"}</title>
        <div className = "flex flex-col items-center gap-4 min-h-screen bg-white font-sans text-black">
            {boat ? boatInfo(boat) : <p>Loading data.....</p>}
        </div>
        {isCalendarOpen && boat && (
            <ReservationModal
                pricePerDay={boat.dnevnacijenanajma}
                onClose={() => setIsCalendarOpen(false)}
                onConfirm={handleReserve}
                capacity={boat.kapacitet}
                oprema={oprema}
                usluge={usluge}
                boatId={Number(boatId)}
            />
        )}
    <Footer/>
    </>)
}
export default Vessel;
