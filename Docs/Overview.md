The game runs in campaigns. A campaign is an interconnected cluster of servers running a game event independently from
other campaigns. On the server side a campaign is run by the single campaign server which orchestrates the campaign and
multiple shard servers, each managing a single shard. The term "Gameplay" refers to shard servers and clients.

The solution consists of the following projects:

- `Soteo.AuthServer` - ASP.NET authentication server managing user accounts and issues tokens.
- `Soteo.Core` - Abstract game logic independent from Godot. Provides API for adding custom content.
- `Soteo.Content` - Concrete implementations of abstractions from Core: Units, Abilities, Items, etc.
- `Soteo.Util` - Language level utilities extending standard libraries.
- `Soteo` - Main Godot entry point project for the client, the shard server and the campaign server. Contains all Godot
  dependent code.

The shard server runs with a fixed tick rate, all gameplay logic is executed exclusively in _PhysicsProcess.

The client sends commands to the shard server and replicates the state using snapshots and deltas sent by the server.

# Core / Content separation and modding support plans

The game development is currently in a too early stage to make informed choices about modding architecture or to have
actual modding needs that would justify the effort of supporting mods.
Nevertheless, the codebase is divided between core abstract systems in `Soteo.Core` and concrete content in
`Soteo.Content` as a preliminary bounary for future modding support (`Soteo.Core` will become the modding framework and
`Soteo.Content` will become mods).
That way it's possible to use assembly-level encapsulation (using the `internal` accesibility) to minimize
core API's public surface.
Given the aforementioned lack of knowledge about what kind of API mods will or will not require, a restrictive
encapsulation strategy is employed, where Core types and members are not exposed publicly until an actual need for that
functionality arises (the entry point `Soteo` project can see internals of `Core`, since it's logically also a part
of the core framework).

# Entry points and dependency injection

`Main` is the entry point which starts the game by reading the command line args and loading an apporopriate scene
which contains actual startup logic.

`GameplayMain` node is the entry point for the client and the shard server that sets up dependency injection and creates
services. Scoped services are instanced once per every loaded shard.
For the server, they are equivalent to singletons, since a shard server handles only one shard.
For the client, they are created for each shard the client connects to and disposed on disconnect.

`CampaignServerMain` node is the entry point for the campaign server.

Constructor dependency injection is used for all classes. When a node needs dependencies, but at the same time it needs
to exist in a scene (which wouldn't allow using constructor injection), it's split into two classes: the plain C# class
and the node class. Most code resides in the plain C# class, which gets its dependencies from a constructor. Among
these dependencies it receives the node, which it uses as a helper to interact with Godot. Other benefits of this
approach include avoidance of manual lifetime management (no need to call Free, GC will collect objects after they are
unreferenced) and ability to use object pooling separately (such as pooling nodes for performance and avoiding pooling
plain C# objects with complex lifetime).

# Error handling

Godot's behavior on an error or an unhandled C# exception is to print an error message and keep going with potentially
invalid state. This complicates error detection, especially when working with multiple processes. Soteo uses
`CrashOnErrorLogger` to crash the game on any Godot error or unhandled C# exception, so that in development it's easier
to spot errors, and in production a campaign can restart from a recent snapshot instead of continuing to run in a
broken state.

# CultureInfo

`CultureInfo` is a common source of errors in C#. Its default value depends on the user's language and it can cause
sneaky OS-language-dependent bugs like the infamous Turkish I problem. Soteo sets the current culture to the invariant
one in `Main`, so that any culture-dependent features work the same regardless of the OS langugage.

# Integer overflow / underflow

In C#, by default, if an integer value overflows or underflows, it silently loops around to a min/max value.
Soteo changes this default using `Directory.Build.props`, so that an exception is thrown in such case.
If the silent looping behavior is intended use the `unchecked` keyword to suppress the exception.

# Concurrency

Most of the codebase is thread-unaware, meaning that it works under the assumption that no other thread is performing
any concurrent reads or writes on the process state. Since Godot always calls scripts on the main thread and uses a
synchronization context that runs async continuations on the main thread, all code runs on the main thread by default,
unless a thread is created explicitly. If any extra threads are created explicitly, they must honor the aforementioned
assumption by not reading or writing any state.

However, when accessing data of other processes, keep in mind that it may be acessed concurently by different
processes and apply usual concurrency control techniques.

# Session lifecyle

A session starts by starting the campaign server and shard servers. They begin in the uninitialized state. In this
state some invariants that are usually relied on always being true may be false
(server processes rely on invariants like having all internal connections to other server processes already established,
having SynchronizedCampaignState immediately available, previous session end state being replicated from the start),
so the cluster works in limited mode, with most of the systems inactive and client connections rejected,
the only thing the cluster does in this state is trying to initialize by establishing internal connections
and exchanging initial data,
such as shared campaign state and shard snapshots from the previous session, after which initialization is considered
complete and client connections are allowed. The game, however, starts paused, to allow players to connect in advance.
After a delay the game unpauses and the session starts. When the session ends, it's paused, then a persistence snapshot
is created and saved for the next session.

Clients have their own initialization sequence, with their own invariants that are relied on normally, but not yet
fulfilled during initialization (having connection to the campaign server established, having SynchronizedCampaignState
immediately available). Until client initialization is complete, it works in limited mode and shows a loading screen
until it's done.

# Entities

Entities are domain objects that have a concrete position in the game world.
The `Entity` class is the base of all entities.
`Unit` and `Projectile` are server side entities containing gameplay logic.
`UnitPuppet` and `ProjectilePuppet` are client side entities containing only presentation logic.

## Units

Units are player characters, NPCs and buildings. Each unit has position and azimuth as well as collections of
stats, abilities and statuses.

### Stats

Each unit has a dictionary of stats containing a numeric value for every existing `Stat`.
Resource stats such as current health can be changed externally for any reason.
Computed stats such as move speed are read-only, derived from default values and statuses.

### Abilities

Units have abilities representing different actions a unit can do: attacks, spells, item usage, as well as passive
effects. `Ability` is the base class for abilities, each specific ability is defined in a stateless singleton derived
class. `AbilityContext` contains state for a specific usage of an ability. Ability class defines various properties of
an ability, as well as its effect. `TakeEffect` method defines the ability's immediate effect. Deferred effects are
implemented using projectiles or statuses.

### Statuses

Statuses are effects that can affect a unit temporarily or permanently (such as for passive abilities).
`Status` is the base class for statuses, each specific status is defined in a stateless singleton derived class.
`StatusContext` contains state for a specific instance of a status. Statuses can hook into unit events, alter stats,
tick with a fixed interval.

### Items

Items represent different kinds of items. `ItemStack` represents a concrete stack of some item in some quantity.
`Item` is the base class for items, each specific item is defined in a stateless singleton derived class.

# Snapshots

Snapshots are data structures storing a state of something at a certain moment of time.
Snapshots are transitively immutable, which means that non only snapshots themselves are immutable,
but they also can only reference other immutable objects.
Snapshots are used for a variety of purposes.
Synchronization snapshots (and their deltas) are used to send relevant shard state to clients.
Persistence snapshots are used to write the entire campaign state to a file, which can then be loaded to continue the
campaign from that state.
Archive snapshots can be used by abilities and statuses to implement effects based on some state in the past,
also, unit AI uses latest archive snapshots to make decisions.

# Networking

Services suffixed `Communicator` manage communications between servers and clients by sending and receiving packets.
They are not used directly, instead `IFromGameplayPacketSender` / `IFromCampaignServerPacketSender` interfaces are used
for sending packets, while handling received packets is done by packet handlers inheriting from `PacketHandler` that are
called automatically by communicators when a matching packet is received. By default they only accept packets
from the server side, add `[AllowClientPackets]` to change it. Handlers allowing client packets are responsible for
validating them.
