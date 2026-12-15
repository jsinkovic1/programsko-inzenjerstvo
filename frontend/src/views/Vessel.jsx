import '../App.css'
import {useEffect, useState} from "react";
import { useParams } from 'react-router-dom';
import placeholder from "../assets/placeholder.svg";
import Header from "../components/Header.jsx";
import ImageGallery from 'react-image-gallery';
import 'react-image-gallery/styles/image-gallery.css';
import {FaMoneyBill, FaBed, FaDoorClosed, FaPeopleGroup, FaLocationDot} from "react-icons/fa6";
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


function Vessel() {
    const { id:boatId } = useParams();
    const boatUrl = `/api/plovilo/${boatId}`
    const [boat, setBoat] = useState(null)
    const [harbor, setHarbor] = useState(null);

    const [searchParams] = useSearchParams();
    const [dateRange, setDateRange] = useState(() => {
        const fromParam = searchParams.get("from");
        const toParam = searchParams.get("to");
        return {
            from: fromParam ? parseISO(fromParam) : undefined,
            to: toParam ? parseISO(toParam) : undefined,
        };
    })

    useEffect(() => {
        fetch(boatUrl).then(response => response.json()).then(data => {
            setBoat(data)
            if (data && data.idluke) {
                fetch("/api/luka")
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

    const navigate=useNavigate();
    const harborPosition = harbor ? [parseFloat(harbor.latituda), parseFloat(harbor.longituda)] : defaultPosition;

    const locationIcon = new DivIcon({
        className: "pin",
        html: renderToString(<FaLocationDot className="text-navy text-5xl -ml-6 -mt-12" />),
        iconSize: [0, 0],
        popupAnchor: [0, -35]
    });
    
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
                    <button className = "fill-accent hover:bg-amber-400 hover:cursor-pointer text-white font-semibold rounded-md px-4 py-2 w-full md:w-auto mt-2">
                        Rezerviraj
                    </button>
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
    <Footer/>
    </>)
}
export default Vessel;