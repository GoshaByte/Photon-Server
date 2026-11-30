#if !NETFRAMEWORK
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;

using ExitGames.Logging;


namespace Photon.Common.Plugins
{
    internal class PluginAssemblyLoadContext : AssemblyLoadContext
    {
        #region .flds

        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private readonly AssemblyDependencyResolver dependencyResolver;
        private int refsCount;

        #endregion

        #region .ctrs

        internal PluginAssemblyLoadContext(AssemblyLoadContext parentLoadContext, string assemblyPath, string name = "") : base(name, isCollectible: true)
        {
            this.ParentContext = parentLoadContext;
            this.dependencyResolver = new AssemblyDependencyResolver(assemblyPath);
            this.AssemblyPath = assemblyPath;
            this.Unloading += ctx =>
            {
                if (log.IsInfoEnabled)
                {
                    log.Info($"Context started unload, ctx:{this}, a:'{assemblyPath}'");
                }
            };
        }

        #endregion

        #region .properties

        public AssemblyLoadContext ParentContext { get; }

        public ref int RefsCount => ref this.refsCount;

        /// <summary>
        /// path to loaded assembly to remove later for index
        /// </summary>
        public string AssemblyPath { get; }

        /// <summary>
        /// cache for loaded assembly to not call internal context methods
        /// </summary>
        public Assembly Assembly { get; set; }

        #endregion


        #region .publics

        public void LoadAssembly(string path)
        {
            Debug.Assert(this.Assembly == null);

            this.Assembly = this.LoadFromAssemblyPath(path);
        }
        #endregion

        #region .methods

        protected override Assembly Load(AssemblyName assemblyName)
        {
            try
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"Context {this} is trying to load '{assemblyName}'");
                }

                if (assemblyName.Name == "PhotonHive"
                    || assemblyName.Name == "PhotonHivePlugin"
                    || assemblyName.Name == "Photon.Plugins.Common")
                {
                    return this.LoadAssemblyFromParentContext(assemblyName);
                }
            }
            catch (Exception e)
            {
                log.Error($"Exception during loading of '{assemblyName.FullName}'", e);
            }

            var filePath = this.dependencyResolver.ResolveAssemblyToPath(assemblyName);

            if (!File.Exists(filePath))
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"Loading of assembly '{assemblyName.FullName}' skipped. there is no file '{filePath}'");
                }
                return null;
            }

            if (log.IsDebugEnabled)
            {
                log.Debug($"Loading of assembly '{assemblyName.Name}', ctx:{this} from '{filePath}'");
            }

            return this.LoadFromAssemblyPath(filePath);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            string libraryPath = this.dependencyResolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            if (libraryPath != null)
            {
                return this.LoadUnmanagedDllFromPath(libraryPath);
            }

            return IntPtr.Zero;
        }

        private Assembly LoadAssemblyFromParentContext(AssemblyName assemblyName)
        {
            if (log.IsDebugEnabled)
            {
                log.Debug($"Loading assembly '{assemblyName}' from app context");
            }

            var asm = this.ParentContext.LoadFromAssemblyName(assemblyName);

                if (log.IsDebugEnabled)
                {
                log.Debug($"Assembly '{assemblyName}' are loaded successfully from parent context: {this.ParentContext}");
            }
            return asm;
        }

        public override string ToString()
        {
            return $"PluginCtx:'{(string.IsNullOrEmpty(this.Name) ? "no name" : this.Name)}'";
        }
        #endregion
    }

    public sealed class PluginAssemblyLoader : IDisposable
    {
        #region .flds
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        private static readonly Dictionary<string, PluginAssemblyLoadContext> s_contexts = new Dictionary<string, PluginAssemblyLoadContext>();

        private PluginAssemblyLoadContext context;

        private string id;
        #endregion

        #region .ctrs

        public PluginAssemblyLoader(string path, AssemblyLoadContext parentLoadContext, string contextName = "")
        {
            this.id = Guid.NewGuid().ToString().Substring(0, 8);
            if (log.IsInfoEnabled)
            {
                log.Info($"Loading assembly. loaderId:{this.id}, p:{path}");
            }

            lock (s_contexts)
            {
                if (!s_contexts.TryGetValue(path, out this.context))
                {
                    this.context = new PluginAssemblyLoadContext(parentLoadContext, path, contextName);
                    this.context.LoadAssembly(path);

                    s_contexts.Add(path, this.context);

                    if (log.IsInfoEnabled)
                    {
                        log.InfoFormat("Context for assembly was added to global index. ctx:{2}, a:{0}, ap:{1}, loaderId:{3}", this.context.Assembly.FullName, this.context.AssemblyPath, this.context, this.id);
                    }
                }
                else if (log.IsDebugEnabled)
                {
                    log.DebugFormat("Context for assembly was reused. ctx:{2}, a:{0}, ap:{1}, loaderId:{3}", this.context.Assembly.FullName, this.context.AssemblyPath, this.context, this.id);
                }
                Interlocked.Increment(ref this.context.RefsCount);
            }
        }

        #endregion

        #region .properties

        public Assembly Assembly => this.context.Assembly;

        #endregion

        #region .methods

        public void Dispose()
        {
            if (log.IsInfoEnabled)
            {
                log.Info($"Disposing of loader for context. loaderId:{this.id}, ctx:{this.context}, path:{this.context.AssemblyPath}");
            }

            if (Interlocked.Decrement(ref this.context.RefsCount) == 0)
            {
                lock (s_contexts)
                {
                    if (this.context.RefsCount == 0)
                    {
                        s_contexts.Remove(this.context.AssemblyPath);

                        if (log.IsInfoEnabled)
                        {
                            log.InfoFormat("Context for assembly was removed from global index. ctx:{2}, a:{0}, ap:{1}, , loaderId:{3}", this.context.Assembly.FullName, this.context.AssemblyPath, this.context, this.id);
                        }
                        this.context.Unload();
                    }
                }
            }
            // unloading should happen once 
            this.context = null;
        }

        #endregion
    }
}
#endif
