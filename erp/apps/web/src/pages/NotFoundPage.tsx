import { ArrowLeft, SearchX } from 'lucide-react';
import { Link } from 'react-router-dom';
export default function NotFoundPage() { return <div className="not-found"><SearchX size={56} /><span>404</span><h1>Faqja nuk u gjet</h1><p>Adresa mund të jetë ndryshuar ose nuk ekziston.</p><Link className="btn btn-primary" to="/dashboard"><ArrowLeft size={17} /> Kthehu te paneli</Link></div>; }
