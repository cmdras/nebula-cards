import { createFileRoute } from '@tanstack/react-router';

export const Route = createFileRoute('/login')({
  component: Login,
});

function Login() {
  return (
    <main className="flex flex-1 flex-col items-center justify-center gap-8 text-center">
      <div>
        <h1 className="text-2xl font-semibold tracking-tight">Sign in</h1>
        <p className="mt-2 text-muted-foreground">Continue with your Microsoft account.</p>
      </div>
      <a
        href="/api/auth/login"
        className="w-full rounded-xl bg-primary px-6 py-3 font-medium text-primary-foreground transition hover:opacity-90"
      >
        Sign in with Microsoft
      </a>
    </main>
  );
}
