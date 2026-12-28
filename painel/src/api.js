const base = import.meta.env.VITE_API ?? 'http://localhost:5000'

//chamada unica para a api//
export async function api(rota, { token, dados } = {}) {
    let resposta
    try {
        resposta = await fetch(base + rota, {
            method: dados ? 'POST' : 'GET',
            headers: {
                'Content-Type': 'application/json',
                ...(token && { Authorization: `Bearer ${token}` })
            },
            body: dados && JSON.stringify(dados)
        })
    } catch {
        throw new Error('API fora do ar')
    }

    //mensagens de erro//
    if (!resposta.ok) {
        const mensagens = {
            401: rota === '/login' ? 'Login ou senha inválidos' : 'Sessão expirada',
            403: 'Sem permissão',
            429: 'Muitas tentativas, espere um minuto'
        }
        const erro = new Error(mensagens[resposta.status] ?? 'Erro na API')
        erro.status = resposta.status
        throw erro
    }
    return resposta.json()
}
