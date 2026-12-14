export default class Harbor
{
    constructor(data)
    {
        this.id = data.idluke
        this.name = data.nazivluke
        this.place = data.mjesto
        this.lat = data.latituda
        this.lng = data.longituda

    }
    
    static async GetAll()
    {
        const res = await fetch("/api/luka")
        const json = await res.json()
        return json.map(x => new Harbor(x))
    }
    
    static async GetById(id)
    {
        const res = await fetch(`/api/luka/${id}`)
        const json = await res.json()
        return new Harbor(json)
    }
}