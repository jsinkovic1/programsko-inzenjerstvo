export default class Image
{
    constructor(data)
    {
        this.id = data.idfotografije
        this.url = data.url
        this.primary = data.glavnaslika
    }
}