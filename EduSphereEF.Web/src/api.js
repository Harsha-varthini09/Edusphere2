import axios from 'axios';
export const api=axios.create({baseURL:'/api'});
api.interceptors.request.use(c=>{const token=sessionStorage.getItem('token');if(token)c.headers.Authorization=`Bearer ${token}`;return c;});
export const errorText=e=>e.response?.data?.message||e.response?.data?.title||'Request failed';
