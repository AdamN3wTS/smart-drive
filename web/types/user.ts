export interface User{
    userId:string,
    name:string,
    email:string,
    isTrial?:boolean,
    fileLimit?:number|null,
}