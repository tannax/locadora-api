import { useDados, data } from './useDados.js'

const reais = v => v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })
const soma = (lista, campo) => lista.reduce((total, x) => total + (x[campo] ?? 0), 0)

//numeros principais da locadora//
export default function Dashboard({ sessao, sair }) {
    const { listas, erro } = useDados(['/equipamentos', '/alugueis', '/ordens-servico'], sessao, sair)
    if (!listas) return <p className={erro && 'erro'}>{erro || 'Carregando o servidor...'}</p>
    const [equipamentos, alugueis, ordens] = listas

    //hoje no horario de brasilia//
    const hoje = new Date().toLocaleDateString('en-CA', { timeZone: 'America/Sao_Paulo' })
    const atrasados = alugueis.filter(a => a.retiradoEm && !a.devolvidoEm && a.fimPrevisto < hoje)
    const consertos = ordens.filter(o => o.status === 'Concluida')

    //receita menos manutencao de cada equipamento//
    const resultado = equipamentos.map(e => {
        const receita = soma(alugueis.filter(a => a.equipamentoId === e.id), 'total')
        const custo = soma(consertos.filter(o => o.equipamentoId === e.id), 'custo')
        return { ...e, receita, custo, saldo: receita - custo }
    }).sort((a, b) => b.saldo - a.saldo)

    const cartoes = [
        ['Alugados', equipamentos.filter(e => e.status === 'Alugado').length],
        ['Em manutenção', equipamentos.filter(e => e.status === 'EmManutencao').length],
        ['Atrasados', atrasados.length],
        ['Receita', reais(soma(alugueis, 'total'))],
        ['Manutenção', reais(soma(consertos, 'custo'))]
    ]

    return (
        <>
            <h1>Dashboard</h1>
            <div className="cartoes">
                {cartoes.map(([rotulo, valor]) => <div key={rotulo}><span>{rotulo}</span><strong>{valor}</strong></div>)}
            </div>

            {atrasados.length > 0 && <h2>Atrasados</h2>}
            <ul>
                {atrasados.map(a => (
                    <li key={a.id}>{equipamentos.find(e => e.id === a.equipamentoId)?.nome} · previsto para {data(a.fimPrevisto)}</li>
                ))}
            </ul>

            <h2>Resultado por equipamento</h2>
            <div className="rolagem">
                <table>
                    <thead><tr><th>Equipamento</th><th>Receita</th><th>Manutenção</th><th>Saldo</th></tr></thead>
                    <tbody>
                        {resultado.map(r => (
                            <tr key={r.id}>
                                <td>{r.nome} ({r.numeroSerie})</td>
                                <td>{reais(r.receita)}</td>
                                <td>{reais(r.custo)}</td>
                                <td className={r.saldo < 0 ? 'erro' : ''}>{reais(r.saldo)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </>
    )
}
