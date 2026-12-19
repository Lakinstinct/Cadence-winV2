import Foundation
import Observation

extension DayClock {
    /// Recomputes each time the model publishes a read, which is when a first activity, a seal or a new previous
    /// day becomes known. Observation fires once per change, so it arms itself again.
    public func follow(_ model: DayModel) {
        withObservationTracking {
            _ = model.load
        } onChange: { [weak self] in
            Task { @MainActor in
                self?.recompute()
                self?.follow(model)
            }
        }
    }
}
