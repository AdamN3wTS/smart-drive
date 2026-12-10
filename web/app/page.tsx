import Link from "next/link";
import TrialButton from "@/components/trial/trialButton";
import { BiUpload, BiSearch, BiBrain } from "react-icons/bi";

const features = [
  {
    icon: BiUpload,
    title: "Upload",
    text: "Photos, PDFs, documents and text files. All in one place.",
  },
  {
    icon: BiBrain,
    title: "AI reads",
    text: "In the background, it looks at your photos and reads your documents to learn what is inside.",
  },
  {
    icon: BiSearch,
    title: "Find",
    text: "Type in plain words, like 'a house with a red roof', and get your file.",
  },
];

export default function Home() {
  return (
    <main className="flex-1 flex flex-col items-center justify-center gap-12 px-6 py-16 text-white">
      <div className="flex flex-col items-center gap-5 text-center max-w-2xl">
        
        <h1 className="text-5xl md:text-6xl font-bold">
          Smart <span className="text-sky-500">Drive</span>
        </h1>
        <p className="text-lg text-neutral-300">
          A drive where you don&apos;t need to remember file names. Describe what you are looking for, and AI does the rest.
        </p>
        <TrialButton />
        <div className="flex flex-wrap justify-center gap-3 mt-2">
          <Link href="/drive" className="rounded-full bg-neutral-700 hover:bg-neutral-600 px-6 py-3 font-medium transition-colors">
            Open drive
          </Link>
          <Link href="/auth/login" className="rounded-full bg-neutral-700 hover:bg-neutral-600 px-6 py-3 font-medium transition-colors">
            Log in
          </Link>
          <Link href="/auth/register" className="rounded-full px-6 py-3 font-medium text-sky-400 hover:text-sky-300 transition-colors">
            Sign up
          </Link>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-4 w-full max-w-4xl">
        {features.map(({ icon: Icon, title, text }) => (
          <div key={title} className="rounded-2xl bg-neutral-700/60 p-6 flex flex-col gap-2">
            <Icon className="text-3xl text-sky-500" />
            <h2 className="text-xl font-semibold">{title}</h2>
            <p className="text-sm text-neutral-300">{text}</p>
          </div>
        ))}
      </div>

      <p className="text-sm text-neutral-500 text-center max-w-md">
        This is a learning project, so some things may not work. Please don&apos;t upload anything important or private.
      </p>
    </main>
  );
}
