using System.Reflection;

[assembly: AssemblyProduct("FlyingClawdPet")]
[assembly: AssemblyCompany(FlyingClawd.Project.Author)]
[assembly: AssemblyCopyright("Copyright (C) 2026 " + FlyingClawd.Project.Author + " (code: GPL-3.0-only)")]
[assembly: AssemblyDescription("永久免费 · 非官方桌宠")]
[assembly: AssemblyVersion(FlyingClawd.Project.Version)]
[assembly: AssemblyFileVersion(FlyingClawd.Project.Version + ".0")]

namespace FlyingClawd
{
    static class Project
    {
        public const string Version = "1.0.10";
        public const string Author = "PrincessCirno9";
        public const string Repository = Author + "/FlyingClawdPet";
        public const string Home = "https://github.com/" + Repository;
    }
}
