import { Link, createFileRoute } from '@tanstack/react-router';
import { Sparkles } from 'lucide-react';

export const Route = createFileRoute('/')({
  component: Home,
});

function Home() {
  return (
    <main className="flex flex-1 flex-col items-center justify-center gap-8 text-center">
      <div className="flex flex-col items-center gap-4">
        <span className="flex size-16 items-center justify-center rounded-2xl bg-primary/10 text-primary">
          <Sparkles className="size-8" />
        </span>
        <div>
          <h1 className="text-3xl font-semibold tracking-tight">Nebula Cards</h1>
          <p className="mt-2 text-muted-foreground">Mobile-first flashcards with spaced repetition.</p>
        </div>
      </div>
      <Link
        to="/login"
        className="w-full rounded-xl bg-primary px-6 py-3 font-medium text-primary-foreground transition hover:opacity-90"
      >
        Get started
      </Link>
    </main>
  );
}
