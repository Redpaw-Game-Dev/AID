using System;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidFieldScopeResolution
	{
		public FieldScope Scope { get; }
		public string Problem { get; }

		public bool IsValid
		{
			get { return Scope != null; }
		}

		private AidFieldScopeResolution(FieldScope scope, string problem)
		{
			Scope = scope;
			Problem = problem;
		}

		public static AidFieldScopeResolution Valid(FieldScope scope)
		{
			if (scope == null)
			{
				throw new ArgumentNullException(nameof(scope));
			}

			return new AidFieldScopeResolution(scope, string.Empty);
		}

		public static AidFieldScopeResolution Invalid(string problem)
		{
			if (string.IsNullOrEmpty(problem))
			{
				throw new ArgumentException("An invalid resolution needs a problem.", nameof(problem));
			}

			return new AidFieldScopeResolution(null, problem);
		}
	}
}
