"use client"

import AuthCard, { AuthInput } from "@/components/auth/authCard";
import { useAuthContext } from "@/context/AuthContext"
import { register as registerApi, me as meApi } from "@/lib/auth"
import { useQueryClient } from "@tanstack/react-query";
import { useState } from "react"

export default function Page() {
    const [name, setName] = useState("")
    const [email, setEmail] = useState("")
    const [password, setPassword] = useState("")
    const [confirmPassword, setConfirmPassword] = useState("")
    const [loading, setLoading] = useState(false)
    const [error, setError] = useState("")
    const { loginContext } = useAuthContext();
    const queryClient = useQueryClient();

    const handleSubmit = async () => {
        if (password !== confirmPassword) {
            setError("Passwords do not match");
            return;
        }
        setLoading(true);
        setError("");
        try {
            const res = await registerApi(name, email, password, confirmPassword);
            if (!res.success) {
                setError("Could not create the account. This email may already be taken.");
                return;
            }
            const token = res.data.accessToken;
            const meRes = await meApi(token);
            queryClient.clear();
            loginContext(token, meRes.data, "/drive");
        } catch {
            setError("Cannot connect to the server. Try again.");
        } finally {
            setLoading(false);
        }
    }

    return (
        <AuthCard
            title="Sign up"
            submitLabel="Create account"
            loading={loading}
            error={error}
            onSubmit={handleSubmit}
            footerText="Already have an account?"
            footerLink={{ href: "/auth/login", label: "Log in" }}
        >
            <AuthInput placeholder="Username" autoComplete="username" type="text" value={name} onChange={(e) => setName(e.target.value)} />
            <AuthInput placeholder="Email" autoComplete="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
            <AuthInput placeholder="Password" autoComplete="new-password" type="password" value={password} onChange={(e) => setPassword(e.target.value)} />
            <AuthInput placeholder="Confirm password" autoComplete="new-password" type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} />
        </AuthCard>
    )
}
