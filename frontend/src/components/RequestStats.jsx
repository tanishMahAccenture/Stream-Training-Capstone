import Icon from './Icon'

export default function RequestStats({ requests }) {
  const open = requests.filter((request) => request.reqStatus === 1).length
  const stats = [
    { label: 'Total Requests', value: requests.length, icon: 'ticket', tone: 'purple', note: 'All service requests' },
    { label: 'Open Requests', value: open, icon: 'clock', tone: 'amber', note: 'Waiting for a resolution' },
    { label: 'Close Requests', value: requests.length - open, icon: 'check', tone: 'green', note: 'Resolved by your IT team' },
  ]
  return <div className="stats-grid">{stats.map((stat) => <section className="stat-card" key={stat.label}><div><p>{stat.label}</p><strong>{stat.value.toString().padStart(2, '0')}</strong><small>{stat.note}</small></div><span className={`stat-icon tone-${stat.tone}`}><Icon name={stat.icon} size={22} /></span></section>)}</div>
}
