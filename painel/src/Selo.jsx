//etiqueta de situacao//
const nomes = { Disponivel: 'Disponível', EmManutencao: 'Em manutenção', Orcada: 'Orçada', Concluida: 'Concluída' }

export default function Selo({ valor }) {
    return <span className={`selo ${valor}`}>{nomes[valor] ?? valor}</span>
}
