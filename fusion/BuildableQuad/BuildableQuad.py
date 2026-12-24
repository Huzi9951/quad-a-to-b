"""Build the manufacturable X-quad in Fusion 360.

Internal units are centimetres. Catalogue envelopes are in docs/drone-build.md.
The frame is original. Motors, props, stack, battery, and camera are the
envelopes of the named parts, with their hole patterns.
"""

import adsk.core
import adsk.fusion
import math
import os
import traceback

LOG_PATH = r"D:\Reusable-Booster\fusion\buildable-build-log.txt"
LOCK_PATH = r"D:\Reusable-Booster\fusion\buildable-build.lock"
SENTINEL = r"D:\Reusable-Booster\fusion\BUILDABLE_OK.txt"
ARCHIVE = r"D:\Reusable-Booster\fusion\BuildableQuad.f3d"
STEP = r"D:\Reusable-Booster\fusion\BuildableQuad.step"
DXF = r"D:\Reusable-Booster\fusion\BuildableQuad-arm.dxf"
PREVIEW = r"D:\Reusable-Booster\fusion\buildable-preview.png"
MANIFEST = os.path.join(
    os.environ.get("APPDATA", ""),
    r"Autodesk\Autodesk Fusion 360\API\AddIns\BuildableQuad\BuildableQuad.manifest",
)

# Aluminium in the library is the probe. Stored value / 2700 is the unit scale.
DENSITY_SCALE = 1.0
NEW = adsk.fusion.FeatureOperations.NewBodyFeatureOperation
JOIN = adsk.fusion.FeatureOperations.JoinFeatureOperation
CUT = adsk.fusion.FeatureOperations.CutFeatureOperation
UP = adsk.fusion.ExtentDirections.PositiveExtentDirection
DOWN = adsk.fusion.ExtentDirections.NegativeExtentDirection

_handlers = []


def log(message):
    os.makedirs(os.path.dirname(LOG_PATH), exist_ok=True)
    with open(LOG_PATH, "a", encoding="utf-8") as handle:
        handle.write(message + "\n")


def disable_autorun():
    try:
        if not os.path.exists(MANIFEST):
            return
        text = open(MANIFEST, encoding="utf-8").read()
        text = text.replace('"runOnStartup": true', '"runOnStartup": false')
        open(MANIFEST, "w", encoding="utf-8").write(text)
    except Exception:
        log("Could not disable autorun:\n" + traceback.format_exc())


class StartupHandler(adsk.core.ApplicationEventHandler):
    def notify(self, args):
        build_safely()


def run(context):
    app = adsk.core.Application.get()
    if app.isStartupComplete:
        build_safely()
    else:
        handler = StartupHandler()
        app.startupCompleted.add(handler)
        _handlers.append(handler)


def stop(context):
    pass


def build_safely():
    if os.path.exists(SENTINEL):
        return
    try:
        fd = os.open(LOCK_PATH, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
        os.close(fd)
    except FileExistsError:
        return
    try:
        if os.path.exists(LOG_PATH):
            os.remove(LOG_PATH)
        log("Build started")
        build()
        with open(SENTINEL, "w", encoding="utf-8") as handle:
            handle.write("ok\n")
        log("BUILD_OK")
        disable_autorun()
    except Exception:
        log("BUILD_FAIL\n" + traceback.format_exc())
        try:
            os.remove(LOCK_PATH)
        except OSError:
            pass


def new_component(parent, name, transform=None):
    if transform is None:
        transform = adsk.core.Matrix3D.create()
    occurrence = parent.occurrences.addNewComponent(transform)
    occurrence.component.name = name
    return occurrence


def z_rotation(degrees):
    matrix = adsk.core.Matrix3D.create()
    matrix.setToRotation(
        math.radians(degrees),
        adsk.core.Vector3D.create(0, 0, 1),
        adsk.core.Point3D.create(0, 0, 0),
    )
    return matrix


def camera_transform():
    placed = adsk.core.Matrix3D.create()
    placed.setToRotation(
        math.radians(20.0),
        adsk.core.Vector3D.create(0, 1, 0),
        adsk.core.Point3D.create(0, 0, 0),
    )
    placed.translation = adsk.core.Vector3D.create(4.2, 0.0, -2.4)
    return placed


def world_xy(x_cm, y_cm, degrees):
    angle = math.radians(degrees)
    cosine = math.cos(angle)
    sine = math.sin(angle)
    return (x_cm * cosine - y_cm * sine, x_cm * sine + y_cm * cosine)


def begin_sketch(comp, name, z_cm):
    planes = comp.constructionPlanes
    plane_input = planes.createInput()
    plane_input.setByOffset(
        comp.xYConstructionPlane, adsk.core.ValueInput.createByReal(z_cm)
    )
    plane = planes.add(plane_input)
    plane.name = name + " plane"
    sketch = comp.sketches.add(plane)
    sketch.name = name + " profile"
    return sketch


def add_rect(sketch, x0, y0, x1, y1):
    lines = sketch.sketchCurves.sketchLines
    corners = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    for index in range(4):
        x_a, y_a = corners[index]
        x_b, y_b = corners[(index + 1) % 4]
        lines.addByTwoPoints(
            adsk.core.Point3D.create(x_a, y_a, 0),
            adsk.core.Point3D.create(x_b, y_b, 0),
        )


def add_polygon(sketch, points):
    lines = sketch.sketchCurves.sketchLines
    for index in range(len(points)):
        x_a, y_a = points[index]
        x_b, y_b = points[(index + 1) % len(points)]
        lines.addByTwoPoints(
            adsk.core.Point3D.create(x_a, y_a, 0),
            adsk.core.Point3D.create(x_b, y_b, 0),
        )


def add_circle(sketch, x_cm, y_cm, radius):
    sketch.sketchCurves.sketchCircles.addByCenterRadius(
        adsk.core.Point3D.create(x_cm, y_cm, 0), radius
    )


def largest_profile(sketch):
    best = None
    best_area = -1.0
    for index in range(sketch.profiles.count):
        profile = sketch.profiles.item(index)
        area = profile.areaProperties().area
        if area > best_area:
            best = profile
            best_area = area
    if best is None:
        raise RuntimeError(sketch.name + " has no closed profile")
    return best


def extrude_profile(comp, name, profile, height_cm, operation, up=True):
    ext_input = comp.features.extrudeFeatures.createInput(profile, operation)
    distance = adsk.fusion.DistanceExtentDefinition.create(
        adsk.core.ValueInput.createByReal(abs(height_cm))
    )
    direction = UP if up else DOWN
    ext_input.setOneSideExtent(distance, direction)
    feature = comp.features.extrudeFeatures.add(ext_input)
    feature.name = name
    return feature


def solid(comp, name, sketch, height_cm, up=True):
    operation = NEW if comp.bRepBodies.count == 0 else JOIN
    return extrude_profile(
        comp, name, largest_profile(sketch), height_cm, operation, up
    )


def cut_circles(comp, name, sketch, depth_cm):
    if sketch.profiles.count < 1:
        raise RuntimeError(name + " has no hole profile")
    for index in range(sketch.profiles.count):
        extrude_profile(
            comp,
            name,
            sketch.profiles.item(index),
            depth_cm,
            CUT,
            up=False,
        )


def cylinder(comp, name, x_cm, y_cm, z_cm, radius, height, up=True):
    sketch = begin_sketch(comp, name, z_cm)
    add_circle(sketch, x_cm, y_cm, radius)
    return solid(comp, name, sketch, height, up)


def find_named(collection, token):
    token = token.lower()
    for index in range(collection.count):
        item = collection.item(index)
        if token in item.name.lower():
            return item
    return None


def density_property(material):
    props = material.materialProperties
    try:
        found = props.itemById("structural_Density")
        if found is not None:
            return found
    except Exception:
        pass
    for index in range(props.count):
        prop = props.item(index)
        label = (prop.name + " " + getattr(prop, "id", "")).lower()
        if "density" in label:
            return prop
    raise RuntimeError("No density property on " + material.name)


def find_material(app, token):
    for index in range(app.materialLibraries.count):
        library = app.materialLibraries.item(index)
        found = find_named(library.materials, token)
        if found is not None:
            return found
    return None


def learn_density_scale(app, design):
    global DENSITY_SCALE
    aluminum = find_material(app, "aluminum")
    if aluminum is None:
        raise RuntimeError("No aluminium material in the libraries")
    probe = design.materials.addByCopy(aluminum, "Density probe")
    prop = density_property(probe)
    if prop.value > 100.0:
        DENSITY_SCALE = 1.0
    else:
        DENSITY_SCALE = prop.value / 2700.0
    log(
        "Aluminium density stored as {} on '{}', scale {}".format(
            prop.value, prop.name, DENSITY_SCALE
        )
    )


def material_of(app, design, name, kg_per_m3):
    existing = design.materials.itemByName(name)
    if existing is not None:
        return existing
    base = find_material(app, "aluminum")
    made = design.materials.addByCopy(base, name)
    density_property(made).value = kg_per_m3 * DENSITY_SCALE
    return made


def paint(comp, material):
    for index in range(comp.bRepBodies.count):
        comp.bRepBodies.item(index).material = material


def force_mass(app, design, comp, grams):
    paint(comp, material_of(app, design, "PETG", 1270.0))
    volume = 0.0
    for index in range(comp.bRepBodies.count):
        volume += comp.bRepBodies.item(index).physicalProperties.volume
    if volume < 1.0e-6:
        raise RuntimeError(comp.name + " has no volume")
    kg_per_m3 = (grams / volume) * 1000.0
    paint(comp, material_of(app, design, "Mass " + comp.name, kg_per_m3))
    mass = comp.getPhysicalProperties(
        adsk.fusion.CalculationAccuracy.LowCalculationAccuracy
    ).mass
    log(
        "{} target {:.1f} g, volume {:.2f} cm3, now {:.1f} g".format(
            comp.name, grams, volume, mass * 1000.0
        )
    )


def hide_sketches(comp, seen):
    try:
        token = comp.entityToken
    except Exception:
        token = comp.name
    if token in seen:
        return
    seen.add(token)
    for index in range(comp.sketches.count):
        comp.sketches.item(index).isVisible = False
    for index in range(comp.constructionPlanes.count):
        try:
            comp.constructionPlanes.item(index).isLightBulbOn = False
        except Exception:
            pass
    for index in range(comp.occurrences.count):
        hide_sketches(comp.occurrences.item(index).component, seen)


def build_body(comp):
    outer = begin_sketch(comp, "Body", 0.0)
    add_rect(outer, -5.0, -4.8, 5.0, 4.8)
    solid(comp, "Body", outer, 2.4, up=True)
    cavity = begin_sketch(comp, "Cavity", 2.4)
    add_rect(cavity, -4.75, -4.55, 4.75, 4.55)
    cut_circles(comp, "Cavity", cavity, 2.15)
    pad = begin_sketch(comp, "Battery pad", 2.4)
    add_rect(pad, -4.0, -2.1, 4.0, 2.1)
    solid(comp, "Battery pad", pad, 0.2, up=True)
    slots = begin_sketch(comp, "Strap slots", 2.6)
    add_rect(slots, -1.1, -1.95, 1.1, -1.55)
    add_rect(slots, -1.1, 1.55, 1.1, 1.95)
    cut_circles(comp, "Strap slots", slots, 0.2)
    for x_cm, y_cm in ((-1.525, -1.525), (-1.525, 1.525), (1.525, -1.525), (1.525, 1.525)):
        cylinder(comp, "Stack foot", x_cm, y_cm, 0.25, 0.30, 0.40, up=True)
    slot = begin_sketch(comp, "Lead slot", 2.2)
    add_rect(slot, -5.1, -0.9, -4.6, 0.9)
    cut_circles(comp, "Lead slot", slot, 1.0)


def build_battery(comp):
    sketch = begin_sketch(comp, "Battery", 2.6)
    add_rect(sketch, -3.9, -1.975, 3.9, 1.975)
    solid(comp, "Battery", sketch, 3.3, up=True)


def build_stack(comp):
    plate = begin_sketch(comp, "Stack", 0.50)
    add_rect(plate, -2.28, -2.20, 2.28, 2.20)
    for x_cm in (-1.525, 1.525):
        for y_cm in (-1.525, 1.525):
            add_circle(plate, x_cm, y_cm, 0.20)
    solid(comp, "Stack", plate, 1.83, up=True)


def build_gear(comp):
    struts = begin_sketch(comp, "Struts", 0.0)
    for x_cm, y_cm in ((-3.2, -3.2), (-3.2, 3.2), (3.2, -3.2), (3.2, 3.2)):
        add_circle(struts, x_cm, y_cm, 0.35)
    solid(comp, "Struts", struts, 7.0, up=False)
    skids = begin_sketch(comp, "Skids", -7.0)
    add_rect(skids, -7.5, -3.6, 7.5, -2.8)
    add_rect(skids, -7.5, 2.8, 7.5, 3.6)
    solid(comp, "Skids", skids, 0.5, up=False)


def build_gimbal(comp):
    plate = begin_sketch(comp, "Belly plate", 0.2)
    add_rect(plate, 1.0, -2.2, 4.5, 2.2)
    solid(comp, "Belly plate", plate, 0.6, up=False)
    cheeks = begin_sketch(comp, "Cheeks", -0.1)
    add_rect(cheeks, 3.2, -1.85, 6.2, -1.40)
    add_rect(cheeks, 3.2, 1.40, 6.2, 1.85)
    solid(comp, "Cheeks", cheeks, 3.6, up=False)
    axle = comp.sketches.add(comp.xZConstructionPlane)
    axle.name = "Axle profile"
    axle.sketchCurves.sketchCircles.addByCenterRadius(
        adsk.core.Point3D.create(4.2, 2.4, 0), 0.4
    )
    ext_input = comp.features.extrudeFeatures.createInput(
        axle.profiles.item(0), JOIN
    )
    ext_input.setSymmetricExtent(adsk.core.ValueInput.createByReal(2.1), False)
    feature = comp.features.extrudeFeatures.add(ext_input)
    feature.name = "Axle"


def build_housing(comp):
    outer = begin_sketch(comp, "Housing", -1.3)
    add_rect(outer, -0.3, -1.3, 2.3, 1.3)
    solid(comp, "Housing", outer, 2.6, up=True)
    cavity = begin_sketch(comp, "Camera cavity", 0.95)
    add_rect(cavity, -0.1, -0.95, 1.9, 0.95)
    cut_circles(comp, "Camera cavity", cavity, 1.9)
    cylinder(comp, "Lens marker", 2.3, 0.0, -0.3, 0.30, 0.30, up=True)


def build_ratel(comp):
    body = begin_sketch(comp, "Ratel", -0.95)
    add_rect(body, -0.1, -0.95, 1.9, 0.95)
    solid(comp, "Ratel", body, 1.9, up=True)


def arm_points():
    return [
        (4.6, -0.6),
        (12.2, -0.6),
        (12.2, -1.6),
        (15.8, -1.6),
        (15.8, 1.6),
        (12.2, 1.6),
        (12.2, 0.6),
        (4.6, 0.6),
    ]


def build_arm(comp):
    plate = begin_sketch(comp, "Arm", 0.25)
    add_polygon(plate, arm_points())
    solid(comp, "Arm", plate, 0.30, up=True)
    holes = begin_sketch(comp, "Arm holes", 0.55)
    for x_cm in (13.2, 14.8):
        for y_cm in (-0.8, 0.8):
            add_circle(holes, x_cm, y_cm, 0.16)
    for y_cm in (-0.35, 0.35):
        add_circle(holes, 4.85, y_cm, 0.16)
    cut_circles(comp, "Arm holes", holes, 0.30)
    drawing = begin_sketch(comp, "Arm drawing", 0.25)
    add_polygon(drawing, arm_points())
    for x_cm in (13.2, 14.8):
        for y_cm in (-0.8, 0.8):
            add_circle(drawing, x_cm, y_cm, 0.16)
    for y_cm in (-0.35, 0.35):
        add_circle(drawing, 4.85, y_cm, 0.16)
    return drawing


def build_motor(comp):
    cylinder(comp, "Motor base", 14.0, 0.0, 0.55, 1.45, 0.30, up=True)
    cylinder(comp, "Motor bell", 14.0, 0.0, 0.85, 1.45, 1.625, up=True)
    cylinder(comp, "Motor shaft", 14.0, 0.0, 2.475, 0.25, 1.35, up=True)


def blade_points(angle_deg, sweep):
    angle = math.radians(angle_deg)
    direction = (math.cos(angle), math.sin(angle))
    side = (-math.sin(angle), math.cos(angle))
    root = 0.85
    tip = 6.567
    half = 0.55
    shift = sweep
    points = []
    for radius, offset in (
        (root, -half),
        (tip, -half + shift),
        (tip, half + shift),
        (root, half),
    ):
        points.append(
            (
                14.0 + direction[0] * radius + side[0] * offset,
                direction[1] * radius + side[1] * offset,
            )
        )
    return points


def build_prop(comp, clockwise):
    hub = begin_sketch(comp, "Hub", 2.475)
    add_circle(hub, 14.0, 0.0, 0.70)
    solid(comp, "Hub", hub, 0.68, up=True)
    bore = begin_sketch(comp, "Bore", 3.155)
    add_circle(bore, 14.0, 0.0, 0.25)
    cut_circles(comp, "Bore", bore, 0.68)
    sweep = -1.1 if clockwise else 1.1
    for index, angle in enumerate((0.0, 120.0, 240.0)):
        sketch = begin_sketch(comp, "Blade {}".format(index + 1), 2.70)
        add_polygon(sketch, blade_points(angle, sweep))
        solid(comp, "Blade {}".format(index + 1), sketch, 0.12, up=True)


def build_guard(comp):
    outer = begin_sketch(comp, "Guard", 2.50)
    add_circle(outer, 14.0, 0.0, 7.25)
    solid(comp, "Guard", outer, 0.60, up=True)
    inner = begin_sketch(comp, "Guard bore", 3.10)
    add_circle(inner, 14.0, 0.0, 6.99)
    cut_circles(comp, "Guard bore", inner, 0.60)
    for name, x0, x1 in (("Inner rib", 7.01, 12.0), ("Outer rib", 16.0, 20.99)):
        rib = begin_sketch(comp, name, 0.55)
        add_rect(rib, x0, -0.20, x1, 0.20)
        solid(comp, name, rib, 0.40, up=True)


def add_fasteners(comp, angle):
    for ox in (-0.8, 0.8):
        for oy in (-0.8, 0.8):
            x_cm, y_cm = world_xy(14.0 + ox, oy, angle)
            cylinder(comp, "Motor screw head", x_cm, y_cm, -0.05, 0.28, 0.30, True)
            cylinder(comp, "Motor screw", x_cm, y_cm, 0.25, 0.15, 1.00, True)
    for oy in (-0.35, 0.35):
        x_cm, y_cm = world_xy(4.85, oy, angle)
        cylinder(comp, "Arm screw head", x_cm, y_cm, 0.55, 0.28, 0.30, True)
        cylinder(comp, "Arm screw", x_cm, y_cm, -0.24, 0.15, 0.79, True)
        cylinder(comp, "Arm nut", x_cm, y_cm, -0.48, 0.32, 0.24, True)
    x_cm, y_cm = world_xy(14.0, 0.0, angle)
    cylinder(comp, "Prop nut", x_cm, y_cm, 3.155, 0.40, 0.47, True)


def add_stack_screws(comp):
    for x_cm in (-1.525, 1.525):
        for y_cm in (-1.525, 1.525):
            cylinder(comp, "Stack screw head", x_cm, y_cm, 2.33, 0.28, 0.30, True)
            cylinder(comp, "Stack screw", x_cm, y_cm, -0.17, 0.15, 2.50, True)


def add_clamp_screw(comp):
    planes = comp.constructionPlanes
    plane_input = planes.createInput()
    plane_input.setByOffset(
        comp.xZConstructionPlane, adsk.core.ValueInput.createByReal(1.35)
    )
    plane = planes.add(plane_input)
    plane.name = "Clamp plane"
    sketch = comp.sketches.add(plane)
    sketch.name = "Clamp profile"
    sketch.sketchCurves.sketchCircles.addByCenterRadius(
        adsk.core.Point3D.create(4.2, 2.4, 0), 0.15
    )
    ext_input = comp.features.extrudeFeatures.createInput(
        sketch.profiles.item(0), NEW
    )
    ext_input.setOneSideExtent(
        adsk.fusion.DistanceExtentDefinition.create(
            adsk.core.ValueInput.createByReal(1.2)
        ),
        UP,
    )
    feature = comp.features.extrudeFeatures.add(ext_input)
    feature.name = "Clamp screw"


def add_parameter(design, name, expression, units, comment):
    design.userParameters.add(
        name, adsk.core.ValueInput.createByString(expression), units, comment
    )


def build():
    app = adsk.core.Application.get()
    app.documents.add(adsk.core.DocumentTypes.FusionDesignDocumentType)
    design = adsk.fusion.Design.cast(app.activeProduct)
    log("Document length unit: " + design.unitsManager.defaultLengthUnits)
    learn_density_scale(app, design)
    root = design.rootComponent

    add_parameter(design, "motorDiagonal", "280 mm", "mm", "Motor to motor diagonal")
    add_parameter(design, "propDiameter", "131.8 mm", "mm", "Gemfan 51466 V2 diameter")
    add_parameter(design, "guardClearance", "4 mm", "mm", "Radial gap from prop tip to guard")
    add_parameter(design, "motorMount", "16 mm", "mm", "XING2 16 x 16 mm M3 pattern")
    add_parameter(design, "stackMount", "30.5 mm", "mm", "Stack hole pattern")

    air_occ = new_component(root, "Airframe")
    air = air_occ.component
    body = new_component(air, "Body")
    build_body(body.component)
    battery = new_component(air, "Battery")
    build_battery(battery.component)
    stack = new_component(air, "Stack")
    build_stack(stack.component)
    gear = new_component(air, "LandingGear")
    build_gear(gear.component)
    gimbal = new_component(air, "Gimbal")
    build_gimbal(gimbal.component)
    housing = new_component(air, "CameraHousing", camera_transform())
    build_housing(housing.component)
    camera = new_component(air, "Camera", camera_transform())
    build_ratel(camera.component)

    hardware = new_component(air, "Hardware")
    drawing = None
    motors = []
    props = []
    stations = (
        (45, "FL", False),
        (315, "FR", True),
        (225, "RR", False),
        (135, "RL", True),
    )
    arms = []
    guards = []
    for angle, suffix, clockwise in stations:
        arm = new_component(air, "Arm_" + suffix, z_rotation(angle))
        arm_drawing = build_arm(arm.component)
        if drawing is None:
            drawing = arm_drawing
        arms.append(arm)
        motor = new_component(air, "Motor_" + suffix, z_rotation(angle))
        build_motor(motor.component)
        motors.append(motor)
        prop = new_component(air, "Prop_" + suffix, z_rotation(angle))
        build_prop(prop.component, clockwise)
        props.append(prop)
        guard = new_component(air, "Guard_" + suffix, z_rotation(angle))
        build_guard(guard.component)
        guards.append(guard)
        add_fasteners(hardware.component, angle)
    add_stack_screws(hardware.component)
    clamp = new_component(air, "ClampScrew")
    add_clamp_screw(clamp.component)
    log("Solids built")

    petg = material_of(app, design, "PETG", 1270.0)
    carbon = material_of(app, design, "Carbon plate", 1550.0)
    steel = material_of(app, design, "Fastener steel", 7850.0)
    for comp in (
        body.component,
        gear.component,
        gimbal.component,
        housing.component,
    ):
        paint(comp, petg)
    for arm in arms:
        paint(arm.component, carbon)
    for guard in guards:
        paint(guard.component, petg)
    paint(hardware.component, steel)
    paint(clamp.component, steel)
    force_mass(app, design, battery.component, 203.0)
    force_mass(app, design, stack.component, 34.0)
    force_mass(app, design, camera.component, 5.9)
    for motor in motors:
        force_mass(app, design, motor.component, 30.5)
    for prop in props:
        force_mass(app, design, prop.component, 4.2)

    try:
        plane_sketch = begin_sketch(air, "Gimbal axis", -2.4)
        axis = plane_sketch.sketchCurves.sketchLines.addByTwoPoints(
            adsk.core.Point3D.create(4.2, -2.2, 0),
            adsk.core.Point3D.create(4.2, 2.2, 0),
        )
        point = plane_sketch.sketchPoints.add(adsk.core.Point3D.create(4.2, 0.0, 0))
        geometry = adsk.fusion.JointGeometry.createByPoint(point)
        joint_input = air.asBuiltJoints.createInput(
            camera, gimbal, geometry
        )
        joint_input.setAsRevoluteJointMotion(
            adsk.fusion.JointDirections.CustomJointDirection, axis
        )
        joint = air.asBuiltJoints.add(joint_input)
        joint.name = "GimbalPitch"
        limits = joint.jointMotion.rotationLimits
        limits.isMinimumValueEnabled = True
        limits.isMaximumValueEnabled = True
        limits.minimumValue = math.radians(-40.0)
        limits.maximumValue = math.radians(40.0)
        log("Joint GimbalPitch")
    except Exception:
        log("Joint failed: GimbalPitch\n" + traceback.format_exc())

    physical = air.getPhysicalProperties(
        adsk.fusion.CalculationAccuracy.LowCalculationAccuracy
    )
    log(
        "Mass {:.3f} kg, CM x={:.2f} y={:.2f} z={:.2f} cm".format(
            physical.mass,
            physical.centerOfMass.x,
            physical.centerOfMass.y,
            physical.centerOfMass.z,
        )
    )
    if physical.mass < 0.35 or physical.mass > 1.3:
        raise RuntimeError(
            "Mass {:.3f} kg is outside the shell-model range".format(physical.mass)
        )

    if not drawing.saveAsDXF(DXF):
        raise RuntimeError("DXF export failed")
    log("Wrote " + DXF)
    export = design.exportManager
    export.execute(export.createFusionArchiveExportOptions(ARCHIVE))
    log("Wrote " + ARCHIVE)
    export.execute(export.createSTEPExportOptions(STEP))
    log("Wrote " + STEP)

    adsk.doEvents()
    viewport = app.activeViewport
    view = viewport.camera
    view.isSmoothTransition = False
    view.viewOrientation = adsk.core.ViewOrientations.IsoTopRightViewOrientation
    viewport.camera = view
    viewport.fit()
    adsk.doEvents()
    hide_sketches(root, set())
    adsk.doEvents()
    viewport.saveAsImageFile(PREVIEW, 1600, 1000)
    log("Wrote " + PREVIEW)
