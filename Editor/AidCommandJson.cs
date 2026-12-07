using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LazyRedpaw.AID.Core;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidCommandJson
	{
		private const char ObjectEnd = '}';
		private const char ArrayEnd = ']';

		private static readonly char[] LineBreakCharacters = { (char)0x0085, (char)0x2028, (char)0x2029 };

		private readonly StringBuilder _builder = new();
		private readonly Stack<char> _closers = new();
		private readonly Stack<bool> _hasValues = new();

		public AidCommandJson BeginObject()
		{
			if (_closers.Count > 0 && _closers.Peek() != ArrayEnd)
			{
				var message = "An unnamed object needs an open array or no container.";
				throw new InvalidOperationException(message);
			}

			BeginValue();
			return Open('{', ObjectEnd);
		}

		public AidCommandJson EndObject()
		{
			return Close(ObjectEnd);
		}

		public AidCommandJson BeginArray(string name)
		{
			WriteName(name);
			return Open('[', ArrayEnd);
		}

		public AidCommandJson EndArray()
		{
			return Close(ArrayEnd);
		}

		public AidCommandJson Write(string name, string value)
		{
			if (value == null)
			{
				throw new ArgumentNullException(nameof(value));
			}

			WriteName(name);
			AppendQuoted(value);
			return this;
		}

		public AidCommandJson Write(string name, bool value)
		{
			WriteName(name);
			_builder.Append(value ? "true" : "false");
			return this;
		}

		public AidCommandJson Write(string name, int value)
		{
			WriteName(name);
			_builder.Append(value.ToString(CultureInfo.InvariantCulture));
			return this;
		}

		public AidCommandJson Write(string name, ulong id)
		{
			return Write(name, id.ToString(CultureInfo.InvariantCulture));
		}

		public AidCommandJson Write(string name, IEnumerable<string> values)
		{
			if (values == null)
			{
				throw new ArgumentNullException(nameof(values));
			}

			BeginArray(name);
			foreach (string value in values)
			{
				if (value == null)
				{
					throw new ArgumentException("The collection contains null.", nameof(values));
				}

				BeginValue();
				AppendQuoted(value);
			}

			return EndArray();
		}

		public override string ToString()
		{
			if (_closers.Count > 0)
			{
				throw new InvalidOperationException("An object or array is not closed.");
			}

			return _builder.ToString();
		}

		private void WriteName(string name)
		{
			if (name == null)
			{
				throw new ArgumentNullException(nameof(name));
			}

			if (_closers.Count == 0 || _closers.Peek() != ObjectEnd)
			{
				throw new InvalidOperationException("A named value needs an open object.");
			}

			BeginValue();
			AppendQuoted(name);
			_builder.Append(':');
		}

		private void AppendQuoted(string value)
		{
			int start = _builder.Length;
			JsonStringEscaper.AppendQuoted(_builder, value);
			if (value.IndexOfAny(LineBreakCharacters) < 0)
			{
				return;
			}

			for (int i = _builder.Length - 1; i >= start; i--)
			{
				char c = _builder[i];
				if (Array.IndexOf(LineBreakCharacters, c) >= 0)
				{
					_builder.Remove(i, 1).Insert(i, "\\u" + ((int)c).ToString("x4", CultureInfo.InvariantCulture));
				}
			}
		}

		private void BeginValue()
		{
			if (_hasValues.Count == 0)
			{
				if (_builder.Length > 0)
				{
					throw new InvalidOperationException("The JSON text already has a root value.");
				}

				return;
			}

			if (_hasValues.Pop())
			{
				_builder.Append(',');
			}

			_hasValues.Push(true);
		}

		private AidCommandJson Open(char opener, char closer)
		{
			_builder.Append(opener);
			_closers.Push(closer);
			_hasValues.Push(false);
			return this;
		}

		private AidCommandJson Close(char closer)
		{
			if (_closers.Count == 0 || _closers.Peek() != closer)
			{
				var message = "The innermost open container does not end with this bracket.";
				throw new InvalidOperationException(message);
			}

			_closers.Pop();
			_hasValues.Pop();
			_builder.Append(closer);
			return this;
		}
	}
}
