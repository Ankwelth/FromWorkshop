#if DEBUG
using System;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;

using VRageMath;
using VRage.Game;
using VRage.Collections;
using Sandbox.ModAPI.Ingame;
using VRage.Game.Components;
using VRage.Game.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using Sandbox.Game.EntityComponents;
using SpaceEngineers.Game.ModAPI.Ingame;
using VRage.Game.ObjectBuilders.Definitions;

namespace JetSeat
{
	public sealed class Program : MyGridProgram
	{
#endif
		ThursterWorker worker;
		Program()
		{
			try
			{
				worker = new ThursterWorker(GridTerminalSystem, this.Echo);
			}
			catch (Exception e)
			{
				Echo(e.Message);
				Echo(e.Source);
				Echo(e.StackTrace);
				throw;
			}
			Runtime.UpdateFrequency = UpdateFrequency.Update10;
		}

		void Main(string argument, UpdateType updateType)
		{
			Echo("Tick " + updateType);
			Echo("State  " + worker.currentState);
			try
			{
				worker.Tick(argument);
			}
			catch (Exception e)
			{
				Echo(e.Message);
				Echo(e.Source);
				Echo(e.StackTrace);
			}
		}

		public class ThursterWorker
		{
			public static bool DEBUG = false;
			IMyGridTerminalSystem gridTerminalSystem;
			List<IMyShipController> controllers = new List<IMyShipController>();
			IMyShipController currentController;

			List<string> debugMessages = new List<string>();
			IDictionary<string, Action> arguments;

			public ThursterController thursterController;

			public static Action<string> Echo;

			public ThursterWorker(IMyGridTerminalSystem gridTerminalSystem, Action<string> echo)
			{
				this.gridTerminalSystem = gridTerminalSystem;
				Echo = echo;

				arguments = new Dictionary<string, Action> {
					{"", () => { } },
					{"toggle", () => {} },
					{"toggleMoveForward", () => {thursterController.toggleMoveForward = !thursterController.toggleMoveForward; } },
					{"togglePreciseMode", () => {thursterController.preciseMode = !thursterController.preciseMode; } },
					{"toggleGyroControl", () => {thursterController.controlAllGyros = !thursterController.controlAllGyros; } },
					{"toggleHoverMode", () => {thursterController.keepElevationOverTerrain = !thursterController.keepElevationOverTerrain; } },
				};
			}

			public enum State
			{
				WaitForPlayer,
				Setup,
				Working,
				Idle,
				Error
			}

			public State currentState = State.WaitForPlayer;

			public void Tick(string argument)
			{
				if (!string.IsNullOrWhiteSpace(argument))
				{
					arguments[argument]();
					return;
				}
				debugMessages.ForEach(Echo);

				switch (currentState)
				{
					case State.WaitForPlayer:
						WaitForPlayer();
						break;
					case State.Setup:
						Setup();
						break;
					case State.Working:
						Working();
						break;
					case State.Idle:
						Idle();
						break;
				}
			}

			void WaitForPlayer()
			{
				gridTerminalSystem.GetBlocksOfType(controllers, x => x.CanControlShip);
				currentController = controllers.FirstOrDefault(x => x.IsUnderControl && x.CanControlShip);
				if (currentController == null)
				{
					return;
				}
				currentState = State.Setup;
			}
			void Setup()
			{
				try
				{
					gridTerminalSystem.GetBlocksOfType(controllers, x => x.CanControlShip);
					currentController = controllers.FirstOrDefault(x => x.IsUnderControl && x.CanControlShip);
					if (currentController == null)
					{
						return;
					}

					thursterController = new ThursterController(gridTerminalSystem, currentController);

					this.currentState = State.Working;
				}
				catch (Exception e)//setup failed, nothing to do in this case
				{
					this.currentState = State.Error;
					debugMessages.Add(e.Message);
					debugMessages.Add(e.Source);
					debugMessages.Add(e.StackTrace);
					throw;
				}

			}

			void Working()
			{
				var newController = controllers.FirstOrDefault(x => x.IsUnderControl && x.CanControlShip);
				if (newController == null)
				{
					this.currentState = State.Idle;
					thursterController.ShutDown();
					return;
				}

				thursterController.UpdateFrom(currentController);
				thursterController.Apply();
			}

			void Idle()
			{
				currentController = controllers.FirstOrDefault(x => x.IsUnderControl && x.CanControlShip);
				if (currentController != null)
				{
					this.currentState = State.Setup;
				}
			}

			public class ThursterController
			{
				public Vector2 moveVector = new Vector2();
				public bool toggleMoveForward = false;
				public bool preciseMode = true;
				bool _controlAllGyros = true;
				public bool controlAllGyros
				{
					get { return _controlAllGyros; }
					set
					{
						_controlAllGyros = value;
						gyroController.ControlGyros(value ? 1 : 0f);
					}
				}
				public bool keepElevationOverTerrain = true;
				double targetElevation = 5;
				double currentElevation = 5;

				float maxAngle = 0;
				float totalMass = 0;
				float twr = 0;
				double safeElevation = 0;//vehicle shold maximize thrust below thic to prevent crash

				double thrustOverridePercentage = 1;

				DateTime lastTickTime = DateTime.UtcNow;
				TimeSpan tickTime;

				List<IMyThrust> thrusters = new List<IMyThrust>();
				List<IMyGyro> gyros = new List<IMyGyro>();
				List<IMyReactor> reactors = new List<IMyReactor>();
				List<IMyBatteryBlock> batteries = new List<IMyBatteryBlock>();
				List<IMyCameraBlock> cameras = new List<IMyCameraBlock>();

				GyroController gyroController;


				public ThursterController(IMyGridTerminalSystem gridTerminalSystem, IMyShipController controller)
				{
					gridTerminalSystem.GetBlocksOfType(thrusters, t => t.CubeGrid.EntityId == controller.CubeGrid.EntityId && controller.Orientation.TransformDirection(t.Orientation.Forward) == Base6Directions.Direction.Down);
					gridTerminalSystem.GetBlocksOfType(gyros);
					gridTerminalSystem.GetBlocksOfType(reactors);
					gridTerminalSystem.GetBlocksOfType(batteries);
					gridTerminalSystem.GetBlocksOfType(cameras, t => t.CubeGrid.EntityId == controller.CubeGrid.EntityId && controller.Orientation.TransformDirection(t.Orientation.Forward) == Base6Directions.Direction.Backward);

					gyroController = new GyroController(controller, gyros);
				}

				public void UpdateFrom(IMyShipController controller)
				{
					thrustOverridePercentage = 1;
					/*cameras.ForEach(c =>
					{
						var res = c.Raycast(500);
						Echo($"raycast {res.HitPosition}");
					});*/
					var inputVec = controller.MoveIndicator;
					var yaw = _controlAllGyros ? controller.RotationIndicator.Y : controller.RollIndicator;

					var heightMult = 1f + Math.Sign(inputVec.Y);

					var gravity = gyroController.GetGravity();

					var angleToHorizon = new Vector2D(gravity.X, gravity.Y).Length();
					var angleMult = 1f / (float)Math.Cos(angleToHorizon);
					if (Math.Abs(gravity.X) > 2 || Math.Abs(gravity.Y) > 2) angleMult = 0;//disable thrust if turn over

					var mass = controller.CalculateShipMass().TotalMass * gravity.Z;
					
					var totalThrust = thrusters.Sum(t => t.MaxEffectiveThrust);
					var twr = totalThrust / mass;//max acceleration
					var wtr = mass / totalThrust;
					thrustOverridePercentage *= wtr;//compensate gravity
					thrustOverridePercentage *= angleMult;//compensate gravity assuming tilt
					thrustOverridePercentage *= angleMult;//compensate gravity assuming tilt
					var maxAngle = (float)Math.Acos(wtr) * (preciseMode ? .3f : .7f);
					var maxBrakeAngle = maxAngle * .5f;
					var controllerMatrix = controller.WorldMatrix;
					var velocityVector = controller.GetShipVelocities().LinearVelocity;

					var matrix = Matrix.CreateFromYawPitchRoll(gravity.X, -gravity.Y, 0);//magic
					var alignedVelocity = Vector3.Transform(
						new Vector3(
							velocityVector.Dot(controllerMatrix.Forward),
							velocityVector.Dot(controllerMatrix.Left),
							velocityVector.Dot(controllerMatrix.Up))
						, matrix);

					var effectiveG = twr * 10 - gravity.Z;

					safeElevation = alignedVelocity.Z >= -5
						? double.MinValue
						: alignedVelocity.Z * alignedVelocity.Z / (effectiveG * 1.5)//here should be 2
							+ (inputVec.Y >= 0
							? targetElevation + 5
							: 0);

					var pitch = toggleMoveForward ? -maxAngle / 2 : inputVec.Z == 0 ? MathHelper.Clamp((float)Math.Atan2(alignedVelocity.X, 10), -maxBrakeAngle, maxBrakeAngle) : Math.Sign(inputVec.Z) * maxAngle;
					var roll = inputVec.X == 0 ? MathHelper.Clamp((float)Math.Atan2(alignedVelocity.Y, 10), -maxBrakeAngle, maxBrakeAngle) : Math.Sign(inputVec.X) * maxAngle;

					float upMod = 1f - (float)MathHelper.Clamp(alignedVelocity.Z * .1, -10f, .9f);
					if (controller.TryGetPlanetElevation(MyPlanetElevation.Surface, out currentElevation))
					{
						if (keepElevationOverTerrain)
						{
							if (inputVec.Y != 0)
							{
								targetElevation = currentElevation;
							}
							upMod *= 1 - (float)MathHelper.Clamp(Math.Atan2(currentElevation - targetElevation, 3), -10f, .9f);
						}
						if (currentElevation < safeElevation)
						{
							Echo($"suicide burn");
							thrustOverridePercentage = 100500;
						}
						else
						{	
							thrustOverridePercentage *= heightMult != 1 ? heightMult : upMod;
						}
					}
					else
					{
						thrustOverridePercentage *= heightMult != 1 ? heightMult : upMod;
					}

					thrusters.ForEach(t =>
					{
						t.ThrustOverridePercentage = (float)thrustOverridePercentage;
					});
					gyroController.Apply(gravity.X + pitch, yaw, gravity.Y + roll, tickTime);
				}

				public void Apply()
				{
					var now = DateTime.UtcNow;
					tickTime = now - lastTickTime;
					lastTickTime = now;

				}

				public void ShutDown()
				{
					thrusters.ForEach(t =>
					{
						t.ThrustOverride = 0;
					});
					gyroController.Apply(0, 0, 0, tickTime);
				}
			}

			public class GyroController
			{
				List<KeyValuePair<Matrix, IMyGyro>> gyroMatrixes;
				List<KeyValuePair<Matrix, IMyGyro>> gyrosToControl;
				IMyShipController reference;

				public GyroController(IMyShipController reference, IEnumerable<IMyGyro> gyros)
				{
					this.reference = reference;
					gyroMatrixes = gyros.Select(g =>
					{
						Matrix shipMatrix;
						reference.Orientation.GetMatrix(out shipMatrix);
						Matrix gyroMatrix;
						g.Orientation.GetMatrix(out gyroMatrix);
						var res = shipMatrix * Matrix.Transpose(gyroMatrix);

						return new KeyValuePair<Matrix, IMyGyro>(res, g);
					}).ToList();
					ControlGyros();
				}

				public void ControlGyros(float gyroPercent = 1)
				{
					var gyrosCouuntToControl = (int)(gyroMatrixes.Count * gyroPercent);
					gyrosToControl = gyroMatrixes.Take(gyrosCouuntToControl).ToList();
					foreach (var tuple in gyroMatrixes.Skip(gyrosCouuntToControl))
					{
						var gyro = tuple.Value;
						gyro.Pitch = gyro.Yaw = gyro.Roll = 0;
						gyro.GyroOverride = false;
					}
				}

				public void Apply(float pitch, float yaw, float roll, TimeSpan tickTime)
				{
					var rotationVec = new Vector3D(-pitch, yaw, roll);
					bool applyOverride = rotationVec.Length() > 0;
					foreach (var tuple in gyrosToControl)
					{
						var gyro = tuple.Value;
						if (applyOverride)
						{
							var rotation = Vector3.TransformNormal(rotationVec, tuple.Key) * tickTime.Milliseconds / 1000 * MathHelper.RadiansPerSecondToRPM;
							gyro.Pitch = rotation.X;
							gyro.Yaw = rotation.Y;
							gyro.Roll = rotation.Z;
						}
						gyro.GyroOverride = applyOverride;
					}

				}

				/// <returns>X gravPitch, Y gravRoll, Z gravityVecLength</returns>
				public Vector3 GetGravity()
				{
					var gravityVec = reference.GetNaturalGravity();
					var gravityVecLength = gravityVec.Length();

					var referenceForward = reference.WorldMatrix.Forward;
					var referenceLeft = reference.WorldMatrix.Left;
					var referenceUp = reference.WorldMatrix.Down;
					var gravPitch = (float)Math.Atan2(gravityVec.Dot(referenceForward), gravityVec.Dot(referenceUp));
					var gravRoll = (float)Math.Atan2(gravityVec.Dot(referenceLeft), gravityVec.Dot(referenceUp));

					return new Vector3(gravPitch, gravRoll, gravityVecLength);
				}
			}

			public static class Utils
			{
				public static float ToRadians(float input)
				{
					return (float)Math.PI * input / 180f;
				}
				public static float ToDegrees(float input)
				{
					return input * 180 / (float)Math.PI;
				}

				public static Vector3 Average(IEnumerable<Vector3> input)
				{
					return new Vector3
					{
						X = (float)input.Average(p => p.X),
						Y = (float)input.Average(p => p.Y),
						Z = (float)input.Average(p => p.Z),
					};
				}
				public static Vector3 AverageBlockPosition(IEnumerable<IMyCubeBlock> input)
				{
					return Utils.Average(input.Select(x => x.Position * x.CubeGrid.GridSize));
				}
			}
		}

#if DEBUG
	}
}
#endif