import Link from "next/link";

type Props = {
    title: string,
    submitLabel: string,
    loading: boolean,
    error: string,
    onSubmit: () => void,
    footerText: string,
    footerLink: { href: string, label: string },
    children: React.ReactNode,
};

export default function AuthCard({ title, submitLabel, loading, error, onSubmit, footerText, footerLink, children }: Props) {
    return (
        <main className="flex-1 min-h-screen flex flex-col items-center justify-center gap-6 px-6 text-white">
            <Link href="/" className="text-3xl font-bold">
                Smart <span className="text-sky-500">Drive</span>
            </Link>
            <form
                onSubmit={(e) => {
                    e.preventDefault();
                    onSubmit();
                }}
                className="w-full max-w-sm rounded-2xl bg-neutral-700/60 p-8 flex flex-col gap-4"
            >
                <h1 className="text-2xl font-semibold text-center">{title}</h1>
                {children}
                {error && <p role="alert" className="text-sm text-red-400 text-center">{error}</p>}
                <button
                    type="submit"
                    disabled={loading}
                    className="mt-2 flex items-center justify-center gap-3 rounded-full bg-sky-500 hover:bg-sky-400 py-3 font-medium transition-colors cursor-pointer disabled:opacity-60 disabled:cursor-wait"
                >
                    {loading && <span className="w-4 h-4 rounded-full border-2 border-white border-t-transparent animate-spin" />}
                    {submitLabel}
                </button>
                <p className="text-sm text-neutral-400 text-center">
                    {footerText}{" "}
                    <Link href={footerLink.href} className="text-sky-400 hover:text-sky-300">{footerLink.label}</Link>
                </p>
            </form>
        </main>
    );
}

export function AuthInput(props: React.InputHTMLAttributes<HTMLInputElement>) {
    return (
        <input
            {...props}
            required
            aria-label={props.placeholder}
            className="w-full rounded-full bg-neutral-800 border border-neutral-600 px-5 py-3 outline-none focus:border-sky-500 placeholder:text-neutral-500 transition-colors"
        />
    );
}
