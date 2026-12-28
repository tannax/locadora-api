import { useEffect, useState } from 'react'
import { api } from './api.js'

//carrega as listas completas e executa acoes//
export function useDados(rotas, sessao, sair) {
    const [listas, setListas] = useState(null)
    const [erro, setErro] = useState('')
    const [enviando, setEnviando] = useState(false)
    const token = sessao.token
    const falhou = falha => falha.status === 401 ? sair() : setErro(falha.message)

    //junta todas as paginas//
    async function todos(rota) {
        const itens = []
        for (let pagina = 1; ; pagina++) {
            const parte = await api(`${rota}?pagina=${pagina}`, { token })
            itens.push(...parte)
            if (parte.length < 20) return itens
        }
    }

    const carregar = () => Promise.all(rotas.map(todos)).then(setListas).catch(falhou)

    useEffect(() => { carregar() }, [])

    async function enviar(rota, dados) {
        setErro('')
        setEnviando(true)
        let certo = false
        try {
            await api(rota, { token, dados, metodo: 'POST' })
            certo = true
        } catch (falha) {
            falhou(falha)
        }
        await carregar()
        setEnviando(false)
        return certo
    }

    return { listas, erro, enviando, enviar }
}

//formulario para objeto//
export async function cadastrar(e, rota, enviar) {
    e.preventDefault()
    const form = e.target
    if (await enviar(rota, Object.fromEntries(new FormData(form)))) form.reset()
}

export const data = d => d.split('-').reverse().join('/')
