using System;
using UnityEngine;

public static class BackendApiUrl
{
	public static string Build(string baseUrl, string path)
	{
		if (string.IsNullOrWhiteSpace(baseUrl))
		{
			throw new ArgumentException("The base URL is missing.", "baseUrl");
		}
		Uri uri;
		if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out uri))
		{
			throw new ArgumentException("'" + baseUrl + "' is not an absolute URL.", "baseUrl");
		}
		string text = baseUrl + path;
		Uri uri2;
		if (!Uri.TryCreate(text, UriKind.Absolute, out uri2) || !string.Equals(uri.Host, uri2.Host, StringComparison.OrdinalIgnoreCase) || !string.Equals(uri.Scheme, uri2.Scheme, StringComparison.OrdinalIgnoreCase))
		{
			Debug.LogError(string.Concat(new string[] { "[BackendApiUrl] Refusing request: built URL '", text, "' has a different host or scheme than base URL '", baseUrl, "'." }));
			throw new InvalidOperationException("Refusing to build a backend API URL whose host or scheme does not match its base URL.");
		}
		return text;
	}
}
