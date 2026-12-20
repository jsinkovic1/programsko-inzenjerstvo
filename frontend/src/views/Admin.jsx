import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";
import {Component, useEffect, useState} from "react";
import Vessel from "../models/Vessel.js";
import {FaMinus, FaPlus, FaWrench} from "react-icons/fa6";
import Harbor from "../models/Harbor.js";
import Modal from "../components/Modal.jsx";
import {RiImageAddFill, RiImageAiLine} from "react-icons/ri";

function VesselElement(vessel, harbors, vesselTypes, manufacturers, setModalCallback) {
    const handleDelete = async () => {
        await fetch(`/api/plovilo/${vessel.id}`, {method: "DELETE"})
        window.location.reload()
    }

    return (
        <div className={"flex flex-row justify-end items-center h-10"}>
            <span className={"align-middle grow text-lg"}>
                {vessel.name}
            </span>
            <button onClick={() => {
                setModalCallback(<VesselModal vessel={vessel} harbors={harbors} vesselTypes={vesselTypes}
                                              manufacturers={manufacturers}></VesselModal>)
            }} className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"}/>
            </button>
            <button className={"icon-button w-10 ml-2"} onClick={handleDelete}>
                <FaMinus id={"icon"}/>
            </button>
        </div>
    )
}

function ImageElementCurrent(url, id, primary, disabled, makePrimaryCallback, removeToggleCallback) {
    return (
        <div
            className={"relative h-full bg-gray-100 rounded-md aspect-square flex items-center justify-center " + (primary ? "border-2 border-amber-500" : "") + (disabled ? "border-2 border-red-600" : "")}>
            <img className={"object-scale-down max-h-full"} src={url}></img>
            <button onClick={(e) => makePrimaryCallback(e, id)}
                    className={"icon-button absolute w-8 top-0 left-0 m-2"}>
                <RiImageAiLine/>
            </button>
            <button onClick={(e) => removeToggleCallback(e, id, !disabled)} id={url} className={"icon-button absolute w-8 top-0 right-0 m-2"}>
                <FaMinus/>
            </button>
        </div>
    )
}

function ImageElementNew(url, index, primary, makePrimaryCallback) {
    return (
        <div
            className={"relative h-full bg-gray-100 rounded-md aspect-square flex items-center justify-center " + (primary ? "border-2 border-amber-500" : "")}>
            <img className={"object-scale-down max-h-full"} src={url}></img>
            <button onClick={(e) => makePrimaryCallback(e, index)}
                    className={"icon-button absolute w-8 top-0 left-0 m-2"}>
                <RiImageAiLine/>
            </button>
        </div>
    )
}

class VesselModal extends Component {
    state = {
        primaryCurrent: this.primaryCurrentInit(),
        currentImages: this.props.vessel.images,
        removedImages: [],
        primaryNew: -1,
        newImages: [],
    }
    
    primaryCurrentInit() {
        for (const image in this.props.vessel.images) {
            if (image.primary)
                return image.id;
        }
        return -1;
    }
    

    render() {
        
        const submitCreate = async (formData) => {
            await fetch("/api/plovilo", {
                method: "POST",
                headers: {
                    "Content-type": "application/json; charset=UTF-8"
                },
                body: formData
            })
        }

        const submitUpdate = async (formData) => {
            formData.set("GlavnaNovaIndex", "0")
            await fetch(`/api/plovilo/${vessel.id}`, {
                method: "PUT",
                body: formData
            })
        }

        const handleImageChange = async (e) => {
            let images = []
            for (let i = 0; i < e.target.files.length; i++) {
                const file = e.target.files[i]
                const url = URL.createObjectURL(file)
                images.push(url)
            }

            this.setState({
                ...this.state,
                newImages: images
            })
        }
        
        const makePrimaryCurrent = async (e, id) => {
            e.preventDefault()
            
            this.setState({
                ...this.state,
                primaryCurrent: id,
                primaryNew: -1
            })
        }

        const makePrimaryNew = async (e, index) => {
            e.preventDefault()
            this.setState({
                ...this.state,
                primaryCurrent: -1,
                primaryNew: index
            })
        }

        const handleImageRemove = async (e, id, disable) => {
            e.preventDefault()
            let removed = this.state.removedImages;
            let changedPrimary = null

            if (disable) {
                if (this.state.primaryCurrent === id)
                    changedPrimary = -1
                removed.push(id)
            }
            else
                removed = removed.filter(x => x !== id)
            
            this.setState({
                ...this.state,
                primaryCurrent: changedPrimary ?? this.state.primaryCurrent,
                removedImages: removed
            })
        }

        const vessel = this.props.vessel
        const manufacturers = this.props.manufacturers
        const harbors = this.props.harbors
        const vesselTypes = this.props.vesselTypes
        return <Modal onSubmit={(vessel ? submitUpdate : submitCreate)}
                      title={vessel ? "Uredi plovilo" : "Dodaj novo plovilo"} content={(
            <>
                <div className={"grid grid-cols-2 gap-2"}>
                    <div className={"flex justify-center items-center"}>Naziv plovila</div>
                    <input name={"Nazivplovila"} type="text" required className={"text-input"}
                           placeholder={"Naziv plovila"} defaultValue={vessel?.name}/>
                    <div className={"flex justify-center items-center"}>Godina proizvodnje</div>
                    <input name={"Godinaproizvodnje"} type="number" required className={"text-input"}
                           placeholder={"Godina proizvodnje"} defaultValue={vessel?.yearofproduction}/>
                    <div className={"flex justify-center items-center"}>Kapacitet</div>
                    <input name={"Kapacitet"} type="number" required className={"text-input"} placeholder={"Kapacitet"}
                           defaultValue={vessel?.capacity}/>
                    <div className={"flex justify-center items-center"}>Broj kabina</div>
                    <input name={"Brojkabina"} type="number" required className={"text-input"}
                           placeholder={"Broj kabina"} defaultValue={vessel?.rooms}/>
                    <div className={"flex justify-center items-center"}>Broj lezajeva</div>
                    <input name={"Brojlezajeva"} type="number" required className={"text-input"}
                           placeholder={"Broj lezajeva"} defaultValue={vessel?.beds}/>
                    <div className={"flex justify-center items-center"}>Model</div>
                    <input name={"Model"} type="text" required className={"text-input"} placeholder={"Model"}
                           defaultValue={vessel?.model}/>
                    <div className={"flex justify-center items-center"}>Dnevna cijena najma</div>
                    <input name={"Dnevnacijenanajma"} type="number" required className={"text-input"}
                           placeholder={"Dnevna cijena najma"} defaultValue={vessel?.dailycost}/>
                    <div className={"flex justify-center items-center"}>Luka</div>
                    <select name={"Idluke"} className={"select"}>
                        {harbors.map((harbor) => (<option value={harbor.id}
                                                          selected={(vessel?.harborId === harbor.id)}>{harbor.name}</option>))}
                    </select>
                    <div className={"flex justify-center items-center"}>Tip plovila</div>
                    <select name={"Idtipaplovila"} className={"select"}>
                        {vesselTypes.map((type) => (
                            <option value={type?.idtipaplovila} selected={(type?.idtipaplovila === vessel?.typeId)}>
                                {type?.nazivtipaplovila}
                            </option>
                        ))}
                    </select>
                    <div className={"flex justify-center items-center"}>Proizvođač</div>
                    <select name={"Idproizvodaca"} className={"select"}>
                        {manufacturers.map((manufacturer) => (
                            <option value={manufacturer?.idproizvodaca}
                                    selected={(manufacturer?.idproizvodaca === vessel?.manufacturerId)}>
                                {manufacturer?.nazivproizvodaca}
                            </option>
                        ))}
                    </select>
                    <div className={"flex flex-col items-stretch gap-2 col-span-full"}>
                        <div className={"flex flex-row h-40 items-stretch gap-2 overflow-x-scroll"}>
                            {this.state.currentImages.map(image => ImageElementCurrent(image.url, image.id, image.id === this.state.primaryCurrent, this.state.removedImages.includes(image.id), makePrimaryCurrent, handleImageRemove))}
                        </div>
                        <div className={"flex flex-col p–2 bg-gray-100 rounded-md"}>
                            <div className={"relative w-fit m-2 p-2 h-fit bg-gray-200 rounded-md border-1 border-gray-300"}>
                                <div className={"flex flex-row gap-2 pointer-events-none justify-center items-center align-middle overflow-hidden"}>
                                    <div className={"font-sans justify-center items-center text-nowrap"}>
                                        Dodaj fotografije
                                    </div>
                                    <RiImageAddFill/>
                                </div>
                                <input
                                    className={"absolute top-0 left-0 text-transparent w-full h-full cursor-pointer"}
                                    type="file" name="NoveSlike" accept="image/png, image/jpeg" multiple
                                    onChange={handleImageChange} aria-label={"AWADAW"}>
                                </input>
                            </div>
                            <div className={"flex flex-row gap-2 h-40 m-2"}>
                                {this.state.newImages.map((imageUrl, i) => ImageElementNew(imageUrl, i, i === this.state.primaryNew, makePrimaryNew))}
                            </div>
                        </div>
                    </div>
                </div>
            </>
        )}/>
    }


}

function HarborElement(harbor, setModalCallback) {
    const handleDelete = async () => {
        await fetch(`/api/luka/${harbor.id}`, {method: "DELETE"})
        window.location.reload()
    }

    return (
        <div className={"flex flex-row justify-end items-center h-10"}>
            <span className={"align-middle text-lg grow"}>
                {harbor.name}
            </span>
            <button onClick={() => {
                setModalCallback(HarborModal(harbor))
            }} className={"icon-button fill-accent w-10 ml-2"}>
                <FaWrench id={"icon"}/>
            </button>
            <button className={"icon-button w-10 ml-2"} onClick={handleDelete}>
                <FaMinus id={"icon"}/>
            </button>
        </div>
    )
}

function HarborModal(harbor) {
    const submitCreate = async (formData) => {
        let object = {};
        formData.forEach((value, key) => object[key] = value)
        let json = JSON.stringify(object)
        await fetch("/api/luka", {
            method: "POST",
            headers: {
                "Content-type": "application/json; charset=UTF-8"
            },
            body: json
        })
    }

    const submitUpdate = async (formData) => {
        let object = {};
        formData.forEach((value, key) => object[key] = value)
        let json = JSON.stringify(object)
        await fetch(`/api/luka/${harbor.id}`, {
            method: "PUT",
            headers: {
                "Content-type": "application/json; charset=UTF-8"
            },
            body: json
        })
    }

    return <Modal onSubmit={(harbor ? submitUpdate : submitCreate)} title={(harbor ? "Uredi luku" : "Dodaj novu luku")}
                  content={(
                      <>
                          <div className={"grid grid-cols-2 gap-2"}>
                              <div className={"flex justify-center items-center"}>Naziv luke</div>
                              <input name={"Nazivluke"} type="text" required className={"text-input"}
                                     placeholder={"Naziv luke"} defaultValue={harbor?.name}/>
                              <div className={"flex justify-center items-center"}>Mjesto</div>
                              <input name={"Mjesto"} type="text" required className={"text-input"}
                                     placeholder={"Mjesto"} defaultValue={harbor?.place}/>
                              <div className={"flex justify-center items-center"}>Latituda</div>
                              <input name={"Latituda"} type="number" required step={"0.00001"} className={"text-input"}
                                     placeholder={"Latituda"} defaultValue={harbor?.lat}/>
                              <div className={"flex justify-center items-center"}>Longituda</div>
                              <input name={"Longituda"} type="number" required step={"0.00001"} className={"text-input"}
                                     placeholder={"Longituda"} defaultValue={harbor?.lng}/>
                          </div>

                      </>
                  )}/>
}

function UserElement(user, setModalCallback) {

    return (
        <div className={"flex flex-row justify-end items-center h-10"}>
            <span className={"align-middle text-lg grow"}>
                {user?.ime}
            </span>
            <span className={"align-middle text-lg grow"}>
                {user?.prezime}
            </span>
            <span className={"align-middle text-lg grow"}>
                {user?.mail}
            </span>
            <span className={"align-middle text-lg grow"}>
                {user?.uloga}
            </span>
        </div>
    )
}

export default function Admin() {
    const [vessels, setVessels] = useState(null)
    const [harbors, setHarbors] = useState(null)
    const [activeModal, setActiveModal] = useState(null)
    const [vesselTypes, setVesselTypes] = useState([])
    const [manufacturers, setManufacturers] = useState([])
    const [users, setUsers] = useState(null)

    useEffect(() => {
        fetch("/api/plovilo/tipplovila").then(x => x.json()).then(x => setVesselTypes(x))
    }, []);

    useEffect(() => {
        fetch("/api/plovilo/proizvodac").then(x => x.json()).then(x => setManufacturers(x))
    }, []);

    useEffect(() => {
        Vessel.GetAll().then(data => {
            setVessels(data)
        })
    }, [])

    useEffect(() => {
        Harbor.GetAll().then(data => setHarbors(data))
    }, [])

    useEffect(() => {
        fetch("/api/user").then(x => x.json()).then(x => setUsers(x))
    }, [])

    return (
        <div className={"min-h-dvh h-fit flex flex-col bg-gray-100"}>
            <Header/>
            <div className={"h-full w-full bg-gray-100 grow flex flex-row items-stretch justify-stretch"}>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Plovila
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {vessels?.map(x => VesselElement(x, harbors, vesselTypes, manufacturers, setActiveModal))}
                        <button onClick={() => {
                            setActiveModal(<VesselModal manufacturers={manufacturers} harbors={harbors}
                                                        vesselTypes={vesselTypes}></VesselModal>)
                        }} className={"icon-button fill-primary self-center w-10 ml-2"}>
                            <FaPlus id={"icon"}/>
                        </button>
                    </div>
                </div>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Luke
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {harbors?.map(x => HarborElement(x, setActiveModal))}
                        <button onClick={() => {
                            setActiveModal(HarborModal(null))
                        }} className={"icon-button fill-primary self-center w-10 ml-2"}>
                            <FaPlus id={"icon"}/>
                        </button>

                    </div>
                </div>
                <div className={"island w-full flex flex-col"}>
                    <div className={"text-lg font-title text-gray-800"}>
                        Korisnici
                    </div>
                    <div className={"bg-gray-100 h-full p-2 rounded-md flex flex-col gap-2"}>
                        {users?.map(x => UserElement(x, setActiveModal))}
                    </div>
                </div>
            </div>
            {activeModal}
            <Footer/>
        </div>
    );
}