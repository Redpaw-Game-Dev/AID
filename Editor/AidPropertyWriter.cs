using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace LazyRedpaw.AID.Editor
{
	internal sealed class AidPropertyWriter
	{
		private readonly Object[] _targets;
		private readonly Object _context;
		private readonly string _propertyPath;

		public AidPropertyWriter(SerializedProperty property)
		{
			if (property == null)
			{
				throw new ArgumentNullException(nameof(property));
			}

			SerializedObject serializedObject = property.serializedObject;
			_targets = serializedObject.targetObjects;
			_context = serializedObject.context;
			_propertyPath = property.propertyPath;
		}

		public bool Write(ulong value)
		{
			var targets = new List<Object>(_targets.Length);
			foreach (Object target in _targets)
			{
				if (target != null)
				{
					targets.Add(target);
				}
			}

			if (targets.Count == 0)
			{
				return false;
			}

			using (var serializedObject = new SerializedObject(targets.ToArray(), _context))
			{
				serializedObject.Update();
				SerializedProperty property = serializedObject.FindProperty(_propertyPath);
				if (property == null || !AidSerializedValue.IsULong(property))
				{
					return false;
				}

				property.ulongValue = value;
				return serializedObject.ApplyModifiedProperties();
			}
		}
	}
}
