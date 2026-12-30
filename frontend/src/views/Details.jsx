import '../App.css'
import Header from "../components/Header.jsx";
import {useEffect, useState} from "react";
import { useNavigate } from 'react-router-dom';
import DropdownDiv from "../components/DropdownDiv.jsx";
import RangeSlider from "../components/RangeSlider.jsx";
import CheckboxGroup from '../components/CheckboxGroup.jsx';
import Footer from '../components/Footer.jsx';
import BoatCard from '../components/BoatCard.jsx';

import {DayPicker} from "react-day-picker";
import {format, differenceInCalendarDays} from "date-fns";
import {hr} from "date-fns/locale";
import "react-day-picker/style.css";

const VESSELS_PER_PAGE = 10;

function Details()
{
    const [boats, setBoats] = useState([])
    const navigate=useNavigate()

    const[search, setSearch] = useState("")
    const [priceLower, setPriceLower] = useState("0")
    const [priceHigher, setPriceHigher] = useState("")
    const [maxPrice, setMaxPrice] = useState(0)
    const [vesselTypes, setVesselTypes] = useState([])
    const [selectedTypes, setSelectedTypes] = useState([])
    const [selectedHarbors, setSelectedHarbors] = useState([]) 
    const [resetKey, setResetKey] = useState(0)
    const [openDropdown, setOpenDropdown] = useState(null)
    const [dateRange, setDateRange] = useState({ from: undefined, to: undefined });

    const [capacityLower, setCapacityLower] = useState("1")
    const [capacityHigher, setCapacityHigher] = useState("")
    const [maxCapacity, setMaxCapacity] = useState(0)

    const [cabinLower, setCabinLower] = useState("0")
    const [cabinHigher, setCabinHigher] = useState("")
    const [maxCabin, setMaxCabin] = useState(0)

    const [bedLower, setBedLower] = useState("0")
    const [bedHigher, setBedHigher] = useState("")
    const [maxBed, setMaxBed] = useState(0)

    const [pageNumber, setPageNumber] = useState(1);
    const [totalPages, setTotalPages] = useState(1);
    const [query, setQuery] = useState({ type: "all" }); // moram pamtit pretragu za druge str

    const selectedDays = dateRange.from && dateRange.to ? differenceInCalendarDays(dateRange.to, dateRange.from) + 1 : null

    useEffect(() => {
        const params = new URLSearchParams({ pageNumber, vesselsPerPage: VESSELS_PER_PAGE });
        let url = "/api/plovilo";
        const options = {}

        if (query.type === "search") {
            url = "/api/plovilo/search";
            params.set("name", query.name);
        } else if (query.type === "filter") {
            url = "/api/filter";
            options.method = "POST";
            options.headers = { "Content-Type": "application/json" };
            options.body = JSON.stringify(query.body);
        }

        fetch(`${url}?${params}`, options)
        .then(response => response.json())
        .then(data => {
            //PROVREMENO!!!!! makni kad se restarta server
            if(Array.isArray(data)) {
                const start = (pageNumber - 1) * VESSELS_PER_PAGE
                setBoats(data.slice(start, start + VESSELS_PER_PAGE))
                setTotalPages(Math.max(1, Math.ceil(data.length / VESSELS_PER_PAGE)))
                return
            }

            setBoats(data.vessels)
            setTotalPages(data.totalPages)
        })
        .catch(err => {
            if (err.name !== "AbortError") console.error("Greška: ", err)
        })
    }, [query, pageNumber])

    useEffect(() => { //sve!! ne sam jedna stranica
        const loadValues = async() => {
            const allBoats = []
            let page = 1
            let pages = 1
            do {
                const response = await fetch(`/api/plovilo?pageNumber=${page}&vesselsPerPage=100`)
                if (!response.ok) {
                    return
                }
                const data = await response.json()

                // PRIVREMENO!!!!! makni kad restarta
                if (Array.isArray(data)) {
                    allBoats.push(...data)
                    break
                }

                allBoats.push(...data.vessels)
                pages = data.totalPages
                page++
            } while (page <= pages)

            const highestPrice = Math.max(0, ...allBoats.map(boat => boat.dnevnacijenanajma))
            const roundedP = Math.ceil(highestPrice / 100) * 100
            setMaxPrice(roundedP)
            setPriceHigher(current => current === "" ? String(roundedP) : current)

            const highestCapacity = Math.max(0, ...allBoats.map(boat => boat.kapacitet))
            setMaxCapacity(highestCapacity)
            setCapacityHigher(current => current === "" ? String(highestCapacity) : current)

            const highestCabins = Math.max(0, ...allBoats.map(boat => boat.brojkabina))
            setMaxCabin(highestCabins)
            setCabinHigher(current => current === "" ? String(highestCabins) : current)

            const highestBeds = Math.max(0, ...allBoats.map(boat => boat.brojlezajeva))
            setMaxBed(highestBeds)
            setBedHigher(current => current === "" ? String(highestBeds) : current)
        }

        loadValues()
    })

    // Nazivi luka dohvaćaju se jednom i spremaju kao { idluke: nazivluke },
    // pa se uz svako plovilo ispisuje naziv luke prema njegovom idluke
    const [harborNames, setHarborNames] = useState({})

    useEffect(() => {
        fetch("/api/luka")
        .then(response => response.ok ? response.json() : [])
        .then(data => setHarborNames(Object.fromEntries(data.map(h => [h.idluke, h.nazivluke]))))
        .catch(() => setHarborNames({}))
    }, [])

    useEffect(() => {
        fetch("/api/plovilo/tipplovila")
        .then(response => response.ok ? response.json() : [])
        .then(data => setVesselTypes(data.map(x => x["nazivtipaplovila"])))
        .catch(() => setVesselTypes([]))
    }, [])

        
    const handleFilter = async(e) => {
        e.preventDefault();
        setOpenDropdown(null);

        try {
            const harborIds = Object.entries(harborNames)
                .filter(([id, name]) => selectedHarbors.includes(name))
                .map(([id]) => Number(id))

            const min = v => Number(v) > 0 ? Number(v) : null
            const max = (v, limit) => v !== "" && Number(v) <= limit ? Number(v) : null

            setPageNumber(1)
            setQuery({
                type: "filter",
                body: {
                    priceLower: min(priceLower),
                    priceHigher: max(priceHigher, maxPrice),
                    capacityLower: min(capacityLower),
                    capacityHigher: max(capacityHigher, maxCapacity),
                    cabinNumberLower: min(cabinLower),
                    cabinNumberHigher: max(cabinHigher, maxCabin),
                    bedNumberLower: min(bedLower),
                    bedNumberHigher: max(bedHigher, maxBed),
                    vesselTypes: selectedTypes.length > 0 ? selectedTypes : null,
                    harborIds: harborIds.length > 0 ? harborIds : null,
                    timeFrom: dateRange?.from ? format(dateRange.from, "yyyy-MM-dd") : null,
                    timeTo: dateRange?.to ? format(dateRange.to, "yyyy-MM-dd") : null
                }
            })
        }
        catch(error) {
            console.error("Greška: ", error);
        }
    }

    const handleSearch =async(e) => {
        e.preventDefault();
        setPageNumber(1)
        if (!search.trim()) {
            setQuery({type: "all"})
            return;
        }
        else {
            setQuery({type: "search", name: search.trim()})
        }
    }

    const changePage = (page) => {
        setPageNumber(page)
        window.scrollTo({ top: 0, behavior: "smooth" })
    }

    const handleReset = () => {
        setSearch("");
        setPriceLower("0");
        setPriceHigher(String(maxPrice));
        setSelectedTypes([]);
        setSelectedHarbors([]);
        setDateRange({ from: undefined, to: undefined });
        setResetKey(k => k + 1);
        setCapacityLower("1");
        setCapacityHigher(String(maxCapacity));
        setCabinLower("0");
        setCabinHigher(String(maxCabin));
        setBedLower("0");
        setBedHigher(String(maxBed));
        setPageNumber(1);
        setQuery({type: "all"});
    };

    return (<>
    <Header/>
    <title>Plovila | Charterly</title>
        <div className = "flex flex-col items-center gap-4 min-h-screen bg-white font-sans text-black">
            <div className="w-3/4 mt-4 flex flex-row gap-4">
                <form onSubmit={handleSearch}>
                    <input
                        type="text"
                        placeholder="Pretraži plovila..."
                        value={search}
                        onChange={(e) => setSearch(e.target.value)}
                        className="text-input"
                    />
                </form>
                <DropdownDiv
                    header={
                        dateRange?.from && dateRange?.to 
                            ? `${format(dateRange.from, "dd.MM.", { locale: hr })} - ${format(dateRange.to, "dd.MM.", { locale: hr })}`
                            : "Dani"
                    }
                    isOpen={openDropdown === "Datum"}
                    onToggle={() => setOpenDropdown(openDropdown === "Datum" ? null : "Datum")}
                >
                    <form onSubmit={handleFilter}>
                        <DayPicker
                            mode = "range"
                            selected = {dateRange}
                            onSelect = {setDateRange}
                            numberOfMonths = {2}
                            disabled={{ before: new Date() }} //da nemre select prije danasnjeg datuma
                            locale={hr}
                            
                            
                        />
                        <div className="flex flex-row justify-evenly mt-2 pt-2 border-t">
                            <button type="submit" className="button fill-primary">Pretraži</button>
                            <button type="button" onClick={handleReset} className="button">Poništi</button>
                        </div>
                    </form>
                </DropdownDiv>
                <DropdownDiv 
                    header={"Cijena"}
                    isOpen={openDropdown === "Cijena"}
                    onToggle={() => setOpenDropdown(openDropdown === "Cijena" ? null : "Cijena")}
                >
                    <form onSubmit={handleFilter}>
                         <div className = "flex flex-row">
                            <div className = "flex flex-col text-sm text-gray-700 gap-2 font-semibold">
                                <label>Najniža cijena</label>
                                <input
                                type="number"
                                name="priceLower"
                                min={0}
                                value={priceLower}
                                onChange={(e) => setPriceLower(e.target.value)}
                                className="text-input"
                                />
                            </div>
                            <div className = "flex flex-col text-sm text-gray-700 gap-2 font-semibold">
                                <label>Najviša cijena</label>
                                <input name="priceHigher"
                                type ="number"
                                min={0}
                                value={priceHigher}
                                onChange={(e) => setPriceHigher(e.target.value)}
                                className="text-input"/>
                            </div>
                        </div>
                        {/* Klizač i polja prikazuju istu vrijednost; ako korisnik isprazni polje, ručica stoji na rubu */}
                        {maxPrice > 0 ? (
                            <RangeSlider
                                key={"price-" + resetKey}
                                min={0}
                                max={maxPrice}
                                step={10}
                                valueLow={priceLower === "" ? 0 : Number(priceLower)}
                                valueHigh={priceHigher === "" ? maxPrice : Number(priceHigher)}
                                onChange={(low, high) => {
                                    setPriceLower(String(low))
                                    setPriceHigher(String(high))
                                }}
                            />
                        ) : (
                            <p className="text-sm text-gray-500 my-2">Učitavanje raspona cijena...</p>
                        )}
                        <div className = "flex flex-row justify-evenly">
                            <button type="submit" className="button fill-primary">
                                Pretraži
                            </button>
                            <button type = "button" onClick={handleReset} className="button">
                                Poništi
                            </button>
                        </div>
                    </form>
                </DropdownDiv>
                <DropdownDiv
                    header={"Kapacitet"}
                    isOpen={openDropdown === "Kapacitet"}
                    onToggle={() => setOpenDropdown(openDropdown === "Kapacitet" ? null : "Kapacitet")}
                >
                    <form onSubmit={handleFilter}>
                        <div className = "flex flex-col text-m text-gray-700 gap-2 font-semibold">
                            <label>Kapacitet</label>
                            <label className = "text-sm">{capacityLower} - {capacityHigher}</label>
                            {maxCapacity > 1 ? (
                                <RangeSlider
                                    key={"capacity-" + resetKey}
                                    min={1}
                                    max={maxCapacity}
                                    step={1}
                                    valueLow={capacityLower === "" ? 1 : Number(capacityLower)}
                                    valueHigh={capacityHigher === "" ? maxCapacity : Number(capacityHigher)}
                                    onChange={(low, high) => {
                                        setCapacityLower(String(low))
                                        setCapacityHigher(String(high))
                                    }}
                                />
                            ) : (
                                <p className="text-sm text-gray-500 my-2">Učitavanje...</p>
                            )}

                            <label>Broj kabina</label>
                            <label className = "text-sm">{cabinLower} - {cabinHigher}</label>
                            {maxCabin > 0 ? (
                                <RangeSlider
                                    key={"cabins-" + resetKey}
                                    min={0}
                                    max={maxCabin}
                                    step={1}
                                    valueLow={cabinLower === "" ? 0 : Number(cabinLower)}
                                    valueHigh={cabinHigher === "" ? maxCabin : Number(cabinHigher)}
                                    onChange={(low, high) => {
                                        setCabinLower(String(low))
                                        setCabinHigher(String(high))
                                    }}
                                />
                            ) : (
                                <p className="text-sm text-gray-500 my-2">Učitavanje...</p>
                            )}

                            <label>Broj ležajeva</label>
                            <label className = "text-sm">{bedLower} - {bedHigher}</label>
                            {maxBed > 0 ? (
                                <RangeSlider
                                    key={"beds-" + resetKey}
                                    min={0}
                                    max={maxBed}
                                    step={1}
                                    valueLow={bedLower === "" ? 0 : Number(bedLower)}
                                    valueHigh={bedHigher === "" ? maxBed : Number(bedHigher)}
                                    onChange={(low, high) => {
                                        setBedLower(String(low))
                                        setBedHigher(String(high))
                                    }}
                                />
                            ) : (
                                <p className="text-sm text-gray-500 my-2">Učitavanje...</p>
                            )}
                        </div>
                        <div className = "flex flex-row justify-evenly">
                            <button type="submit" className="button fill-primary">
                                Pretraži
                            </button>
                            <button type = "button" onClick={handleReset} className="button">
                                Poništi
                            </button>
                        </div>
                    </form>
                    
                </DropdownDiv>
                <DropdownDiv 
                    header={"Vrsta plovila"}
                    isOpen={openDropdown === "Vrsta plovila"}
                    onToggle={() => setOpenDropdown(openDropdown === "Vrsta plovila" ? null : "Vrsta plovila")}
                >
                    <form onSubmit={handleFilter}>
                        <CheckboxGroup
                            key={"types-" + resetKey}
                            options={vesselTypes}
                            onChange={setSelectedTypes}
                        />
                        <div className="flex flex-row justify-evenly">
                            <button type="submit" className="button fill-primary">Pretraži</button>
                            <button type="button" onClick={handleReset} className="button">Poništi</button>
                        </div>
                    </form>
                </DropdownDiv>
                <DropdownDiv 
                    header={"Luka"}
                    isOpen={openDropdown === "Luka"}
                    onToggle={() => setOpenDropdown(openDropdown === "Luka" ? null : "Luka")}
                >
                    <form onSubmit={handleFilter}>
                        <CheckboxGroup
                            key={"harbors-" + resetKey}
                            options={Object.values(harborNames)}
                            onChange={setSelectedHarbors}
                        />
                        <div className="flex flex-row justify-evenly">
                            <button type="submit" className="button fill-primary">Pretraži</button>
                            <button type="button" onClick={handleReset} className="button">Poništi</button>
                        </div>
                    </form>
                </DropdownDiv>

            </div>
            {boats.length === 0 ? (
                <p>Nema plovila za prikaz.</p>
            ) : (
                boats.map(boat => (
                    <BoatCard
                        key={boat.idplovila}
                        boat={boat}
                        harborName={harborNames[boat.idluke]}
                        days={selectedDays}
                        dateRange={dateRange}
                    />
                ))
            )}

            {totalPages > 1 && (
                <div className="flex flex-row items-center gap-4">
                    <button type="button" className="bg-transparent text-3xl px-3 cursor-pointer disabled:text-gray-300 disabled:cursor-default" disabled={pageNumber === 1}
                        onClick={() => changePage(pageNumber - 1)}>
                        {"<"}
                    </button>

                    <span>Stranica {pageNumber} od {totalPages}</span>

                    <button type="button" className="bg-transparent text-3xl px-3 cursor-pointer disabled:text-gray-300 disabled:cursor-default" disabled={pageNumber === totalPages}
                        onClick={() => changePage(pageNumber + 1)}>
                        {">"}
                    </button>

                </div>
            )}
        </div>
        <Footer/>
    </>)


}

export default Details;